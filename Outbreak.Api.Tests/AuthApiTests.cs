using System;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Controllers;
using Outbreak.Api.DTOs.Auth;
using Outbreak.Api.Tests.Fakes;
using Xunit;

namespace Outbreak.Api.Tests;

public class AuthApiTests
{
    private readonly FakeAuthService _fakeAuthService;
    private readonly AuthController _authController;

    public AuthApiTests()
    {
        _fakeAuthService = new FakeAuthService();
        _authController = new AuthController(_fakeAuthService, NullLogger<AuthController>.Instance);

        _fakeAuthService.AddUser(
            email: "player_valid@outbreak.local",
            password: "CorrectPassword123!",
            username: "ValidPlayer",
            role: "Player",
            isBanned: false
        );

        _fakeAuthService.AddUser(
            email: "player_banned@outbreak.local",
            password: "CorrectPassword123!",
            username: "BannedPlayer",
            role: "Player",
            isBanned: true
        );
    }

    [Fact]
    public async Task Login_WithCorrectCredentials_ReturnsOkAndValidToken()
    {
        var request = new LoginRequest("player_valid@outbreak.local", "CorrectPassword123!");

        var result = await _authController.Login(request);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<LoginResponse>(okResult.Value);
        Assert.False(string.IsNullOrWhiteSpace(response.IdToken));
        Assert.Equal("player_valid@outbreak.local", response.Profile.Email);
        Assert.Equal("ValidPlayer", response.Profile.Username);
        Assert.False(response.Profile.IsBanned);
    }

    [Fact]
    public async Task Login_WithIncorrectPassword_ReturnsBadRequest()
    {
        var request = new LoginRequest("player_valid@outbreak.local", "WrongPassword999!");

        var result = await _authController.Login(request);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.NotNull(badRequestResult.Value);
        string json = badRequestResult.Value.ToString() ?? "";
        Assert.Contains("Mật khẩu không chính xác", json);
    }

    [Fact]
    public async Task Login_WithNonExistentAccount_ReturnsBadRequest()
    {
        var request = new LoginRequest("non_existent@outbreak.local", "SomePassword123!");

        var result = await _authController.Login(request);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.NotNull(badRequestResult.Value);
        string json = badRequestResult.Value.ToString() ?? "";
        Assert.Contains("Tài khoản không tồn tại", json);
    }

    [Fact]
    public async Task Login_WithBannedAccount_ReturnsForbiddenAccountLocked()
    {
        var bannedUser = _fakeAuthService.Users["player_banned@outbreak.local"];
        string previousSessionId = bannedUser.ActiveSessionId;
        var request = new LoginRequest("player_banned@outbreak.local", "CorrectPassword123!");

        var result = await _authController.Login(request);

        var forbiddenResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbiddenResult.StatusCode);
        Assert.NotNull(forbiddenResult.Value);
        string json = forbiddenResult.Value.ToString() ?? "";
        Assert.Contains("Tài khoản này đã bị khóa.", json);
        Assert.Equal(previousSessionId, bannedUser.ActiveSessionId);
    }

    [Fact]
    public async Task Verify_WithBannedAccount_ReturnsForbiddenAccountLocked()
    {
        var result = await _authController.Verify(new AuthVerifyRequest("banned-token"));

        var forbiddenResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbiddenResult.StatusCode);
        Assert.Contains("Tài khoản này đã bị khóa.", forbiddenResult.Value?.ToString() ?? "");
    }

    [Fact]
    public async Task GoogleLogin_WithBannedAccount_ReturnsForbiddenAccountLocked()
    {
        var result = await _authController.GoogleLogin(new GoogleLoginRequest("banned-google-token"));

        var forbiddenResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbiddenResult.StatusCode);
        Assert.Contains("Tài khoản này đã bị khóa.", forbiddenResult.Value?.ToString() ?? "");
    }

    [Theory]
    [InlineData(nameof(AuthController.RegisterSendOtp), "auth-otp")]
    [InlineData(nameof(AuthController.RegisterConfirm), "auth-general")]
    [InlineData(nameof(AuthController.ForgotPasswordSendOtp), "auth-otp")]
    [InlineData(nameof(AuthController.ForgotPasswordConfirm), "auth-general")]
    [InlineData(nameof(AuthController.Login), "auth-general")]
    [InlineData(nameof(AuthController.Verify), "auth-general")]
    [InlineData(nameof(AuthController.GoogleLogin), "auth-general")]
    public void AuthEndpoints_MustHaveEnableRateLimitingAttribute(string methodName, string expectedPolicy)
    {
        var method = typeof(AuthController).GetMethod(methodName);
        Assert.NotNull(method);

        var rateLimitAttr = method!.GetCustomAttribute<EnableRateLimitingAttribute>();
        Assert.NotNull(rateLimitAttr);
        Assert.Equal(expectedPolicy, rateLimitAttr!.PolicyName);
    }

    [Fact]
    public async Task RegisterFlow_SendOtpAndConfirm_CreatesAccount()
    {
        var sendResult = await _authController.RegisterSendOtp(
            new RegisterSendOtpRequest("new_player@outbreak.local", "NewPlayer"));
        Assert.IsType<OkObjectResult>(sendResult);

        string otp = _fakeAuthService.LastIssuedOtps["Register:new_player@outbreak.local"];
        var confirmResult = await _authController.RegisterConfirm(
            new RegisterConfirmRequest("new_player@outbreak.local", "NewPlayer", "StrongPass123!", otp));

        var ok = Assert.IsType<OkObjectResult>(confirmResult);
        var response = Assert.IsType<LoginResponse>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(response.IdToken));
        Assert.Equal("new_player@outbreak.local", response.Profile.Email);
        Assert.Equal("NewPlayer", response.Profile.Username);
        Assert.True(response.Profile.IsNewUser);
    }

    [Fact]
    public async Task RegisterSendOtp_WithExistingEmail_ReturnsBadRequest()
    {
        var result = await _authController.RegisterSendOtp(
            new RegisterSendOtpRequest("player_valid@outbreak.local", "DupUser"));

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("đã được đăng ký", badRequest.Value?.ToString() ?? "");
    }

    [Fact]
    public async Task RegisterConfirm_WithWrongOtp_ReturnsBadRequest()
    {
        await _authController.RegisterSendOtp(
            new RegisterSendOtpRequest("wrong_otp@outbreak.local", "WrongOtpUser"));

        string issued = _fakeAuthService.LastIssuedOtps["Register:wrong_otp@outbreak.local"];
        string badOtp = issued == "000000" ? "999999" : "000000";

        var result = await _authController.RegisterConfirm(
            new RegisterConfirmRequest("wrong_otp@outbreak.local", "WrongOtpUser", "StrongPass123!", badOtp));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task ForgotPasswordFlow_SendOtpAndConfirm_UpdatesPassword()
    {
        var sendResult = await _authController.ForgotPasswordSendOtp(
            new ForgotPasswordSendOtpRequest("player_valid@outbreak.local"));
        Assert.IsType<OkObjectResult>(sendResult);

        string otp = _fakeAuthService.LastIssuedOtps["ResetPassword:player_valid@outbreak.local"];
        var confirmResult = await _authController.ForgotPasswordConfirm(
            new ForgotPasswordConfirmRequest("player_valid@outbreak.local", otp, "NewStrongPass999!"));
        Assert.IsType<OkObjectResult>(confirmResult);

        var loginResult = await _authController.Login(
            new LoginRequest("player_valid@outbreak.local", "NewStrongPass999!"));
        Assert.IsType<OkObjectResult>(loginResult);
    }

    [Fact]
    public async Task ForgotPasswordSendOtp_WithBannedAccount_ReturnsForbidden()
    {
        var result = await _authController.ForgotPasswordSendOtp(
            new ForgotPasswordSendOtpRequest("player_banned@outbreak.local"));

        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task ForgotPasswordConfirm_WithBannedAccount_ReturnsForbidden()
    {
        var result = await _authController.ForgotPasswordConfirm(
            new ForgotPasswordConfirmRequest("player_banned@outbreak.local", "123456", "NewStrongPass999!"));

        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task ForgotPasswordSendOtp_WithNonExistentEmail_ReturnsBadRequest()
    {
        var result = await _authController.ForgotPasswordSendOtp(
            new ForgotPasswordSendOtpRequest("ghost@outbreak.local"));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Verify_WithEmptyIdToken_ReturnsBadRequest()
    {
        var result = await _authController.Verify(new AuthVerifyRequest(""));
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("idToken is required", badRequest.Value?.ToString() ?? "");
    }
}


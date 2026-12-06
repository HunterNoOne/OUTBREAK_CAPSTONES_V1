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

    [Fact]
    public async Task ValidateSession_WithBannedAccount_ReturnsInvalidWithBannedReason()
    {
        var bannedUser = _fakeAuthService.Users["player_banned@outbreak.local"];
        var result = await _authController.ValidateSession(
            new ValidateSessionRequest(bannedUser.Uid, bannedUser.ActiveSessionId));

        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<ValidateSessionResponse>(okResult.Value);
        Assert.False(response.IsValid);
        Assert.Equal("banned", response.Reason);
        Assert.Equal("Tài khoản của bạn đã bị khóa.", response.Message);
    }

    [Fact]
    public async Task ValidateSession_WithValidActiveUser_ReturnsValid()
    {
        var validUser = _fakeAuthService.Users["player_valid@outbreak.local"];
        var result = await _authController.ValidateSession(
            new ValidateSessionRequest(validUser.Uid, validUser.ActiveSessionId));

        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<ValidateSessionResponse>(okResult.Value);
        Assert.True(response.IsValid);
    }

    [Theory]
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
    public async Task Verify_WithEmptyIdToken_ReturnsBadRequest()
    {
        var result = await _authController.Verify(new AuthVerifyRequest(""));
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("idToken is required", badRequest.Value?.ToString() ?? "");
    }
}


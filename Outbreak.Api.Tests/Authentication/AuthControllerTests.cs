using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Controllers;
using Outbreak.Api.DTOs.Auth;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class FakeAuthService : IAuthService
{
    public bool LoginShouldSucceed { get; set; } = true;
    public string LoginMessage { get; set; } = "Đăng nhập thành công.";
    public LoginResponse? LoginData { get; set; }

    public bool SendOtpShouldSucceed { get; set; } = true;
    public string SendOtpMessage { get; set; } = "Mã OTP đã được gửi.";

    public bool ConfirmShouldSucceed { get; set; } = true;
    public string ConfirmMessage { get; set; } = "Đăng ký thành công.";
    public UserProfileDto? ConfirmProfile { get; set; }

    public ValidateSessionResponse ValidateResponse { get; set; } = new(true, "");

    public Task<(bool Success, string Message, LoginResponse? Data)> LoginWithEmailPasswordAsync(LoginRequest request)
    {
        return Task.FromResult((LoginShouldSucceed, LoginMessage, LoginData));
    }

    public Task<UserProfileDto> VerifyAndUpsertAsync(string idToken)
    {
        return Task.FromResult(new UserProfileDto("fake_uid", "FakeUser", "fake@outbreak.com", "", 1000, false));
    }

    public Task<UserProfileDto> LoginWithGoogleAsync(string idToken)
    {
        return Task.FromResult(new UserProfileDto("google_uid", "GoogleUser", "google@outbreak.com", "", 1000, false));
    }

    public Task<(bool Success, string Message)> SendRegistrationOtpAsync(string email, string? username)
    {
        return Task.FromResult((SendOtpShouldSucceed, SendOtpMessage));
    }

    public Task<(bool Success, string Message, UserProfileDto? Profile)> ConfirmRegistrationAsync(RegisterConfirmRequest request)
    {
        return Task.FromResult((ConfirmShouldSucceed, ConfirmMessage, ConfirmProfile));
    }

    public Task<ValidateSessionResponse> ValidateSessionAsync(ValidateSessionRequest request)
    {
        return Task.FromResult(ValidateResponse);
    }
}

public class AuthControllerTests
{
    private readonly FakeAuthService _fakeAuthService;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _fakeAuthService = new FakeAuthService();
        _controller = new AuthController(_fakeAuthService, NullLogger<AuthController>.Instance);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkWithLoginResponse()
    {
        // Arrange
        var request = new LoginRequest("player@outbreak.com", "ValidPassword123!");
        _fakeAuthService.LoginShouldSucceed = true;
        var profile = new UserProfileDto(
            Uid: "user_123",
            Username: "PlayerOne",
            Email: "player@outbreak.com",
            AvatarUrl: "",
            EloRating: 1000,
            IsNewUser: false,
            SessionId: Guid.NewGuid().ToString(),
            Role: "Player",
            IsBanned: false
        );
        _fakeAuthService.LoginData = new LoginResponse("mock_jwt_token", profile);

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        var responseData = Assert.IsType<LoginResponse>(okResult.Value);
        Assert.Equal("player@outbreak.com", responseData.Profile.Email);
        Assert.False(responseData.Profile.IsBanned);
    }

    [Fact]
    public async Task Login_IncorrectPassword_ReturnsBadRequest()
    {
        // Arrange
        var request = new LoginRequest("player@outbreak.com", "WrongPassword!");
        _fakeAuthService.LoginShouldSucceed = false;
        _fakeAuthService.LoginMessage = "Tài khoản hoặc mật khẩu không chính xác.";
        _fakeAuthService.LoginData = null;

        // Act
        var result = await _controller.Login(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task Login_BannedAccount_ReturnsBadRequestWithBannedMessage()
    {
        // Arrange
        var request = new LoginRequest("banned@outbreak.com", "AnyPassword123!");
        _fakeAuthService.LoginShouldSucceed = false;
        _fakeAuthService.LoginMessage = "Tài khoản của bạn đã bị khóa.";
        _fakeAuthService.LoginData = null;

        // Act
        var result = await _controller.Login(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task RegisterSendOtp_ValidEmail_ReturnsOk()
    {
        // Arrange
        var request = new RegisterSendOtpRequest("newplayer@outbreak.com", "NewPlayer");
        _fakeAuthService.SendOtpShouldSucceed = true;

        // Act
        var result = await _controller.RegisterSendOtp(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
    }

    [Fact]
    public async Task RegisterSendOtp_EmailAlreadyExists_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterSendOtpRequest("existing@outbreak.com", "Player");
        _fakeAuthService.SendOtpShouldSucceed = false;
        _fakeAuthService.SendOtpMessage = "Email đã được sử dụng bởi một tài khoản khác.";

        // Act
        var result = await _controller.RegisterSendOtp(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task RegisterConfirm_InvalidOtp_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterConfirmRequest(
            Email: "newplayer@outbreak.com",
            Password: "Password123!",
            Username: "NewPlayer",
            Otp: "000000"
        );
        _fakeAuthService.ConfirmShouldSucceed = false;
        _fakeAuthService.ConfirmMessage = "Mã OTP không chính xác hoặc đã hết hạn.";

        // Act
        var result = await _controller.RegisterConfirm(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task ValidateSession_KickedDevice_ReturnsInvalidSession()
    {
        // Arrange
        var request = new ValidateSessionRequest("user_123", "old_session_guid");
        _fakeAuthService.ValidateResponse = new ValidateSessionResponse(false, "Phiên đăng nhập đã hết hạn.");

        // Act
        var result = await _controller.ValidateSession(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var responseData = Assert.IsType<ValidateSessionResponse>(okResult.Value);
        Assert.False(responseData.IsValid);
    }
}

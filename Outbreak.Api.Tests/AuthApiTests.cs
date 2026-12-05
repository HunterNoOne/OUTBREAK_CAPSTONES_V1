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

/// <summary>
/// STT 1 & STT 2 (Loại test: Integration/API):
/// 1. Đăng nhập đúng/sai; tài khoản bị khóa
/// 2. Đăng ký với OTP đúng/sai/hết hạn
/// </summary>
public class AuthApiTests
{
    private readonly FakeAuthService _fakeAuthService;
    private readonly AuthController _authController;

    public AuthApiTests()
    {
        _fakeAuthService = new FakeAuthService();
        _authController = new AuthController(_fakeAuthService, NullLogger<AuthController>.Instance);

        // Chuẩn bị dữ liệu mẫu cho STT 1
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

    // ══════════════════════════════════════════════════════════════════════
    // STT 1: ĐĂNG NHẬP ĐÚNG / SAI / TÀI KHOẢN BỊ KHÓA (Integration/API)
    // ══════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Login_WithCorrectCredentials_ReturnsOkAndValidToken()
    {
        // Arrange
        var request = new LoginRequest("player_valid@outbreak.local", "CorrectPassword123!");

        // Act
        var result = await _authController.Login(request);

        // Assert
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
        // Arrange
        var request = new LoginRequest("player_valid@outbreak.local", "WrongPassword999!");

        // Act
        var result = await _authController.Login(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.NotNull(badRequestResult.Value);
        string json = badRequestResult.Value.ToString() ?? "";
        Assert.Contains("Mật khẩu không chính xác", json);
    }

    [Fact]
    public async Task Login_WithNonExistentAccount_ReturnsBadRequest()
    {
        // Arrange
        var request = new LoginRequest("non_existent@outbreak.local", "SomePassword123!");

        // Act
        var result = await _authController.Login(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.NotNull(badRequestResult.Value);
        string json = badRequestResult.Value.ToString() ?? "";
        Assert.Contains("Tài khoản không tồn tại", json);
    }

    [Fact]
    public async Task Login_WithBannedAccount_ReturnsForbiddenAccountLocked()
    {
        // Arrange
        var bannedUser = _fakeAuthService.Users["player_banned@outbreak.local"];
        string previousSessionId = bannedUser.ActiveSessionId;
        var request = new LoginRequest("player_banned@outbreak.local", "CorrectPassword123!");

        // Act
        var result = await _authController.Login(request);

        // Assert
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

    // ══════════════════════════════════════════════════════════════════════
    // STT 2: ĐĂNG KÝ VỚI OTP ĐÚNG / SAI / HẾT HẠN (Integration/API)
    // ══════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task RegisterConfirm_WithCorrectOtp_ReturnsOkAndUserProfile()
    {
        // Arrange
        string email = "new_registrant@outbreak.local";
        string otpCode = "654321";
        _fakeAuthService.SetOtp(email, otpCode, DateTime.UtcNow.AddMinutes(5), isUsed: false, username: "NewPlayer");

        var request = new RegisterConfirmRequest(email, "StrongPass123!", "NewPlayer", otpCode);

        // Act
        var result = await _authController.RegisterConfirm(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var profile = Assert.IsType<UserProfileDto>(okResult.Value);
        Assert.Equal(email, profile.Email);
        Assert.Equal("NewPlayer", profile.Username);
        Assert.True(profile.IsNewUser);
        Assert.False(profile.IsBanned);
    }

    [Fact]
    public async Task RegisterConfirm_WithIncorrectOtp_ReturnsBadRequest()
    {
        // Arrange
        string email = "test_wrong_otp@outbreak.local";
        _fakeAuthService.SetOtp(email, "111222", DateTime.UtcNow.AddMinutes(5), isUsed: false);

        var request = new RegisterConfirmRequest(email, "StrongPass123!", "PlayerOne", "999888"); // OTP sai

        // Act
        var result = await _authController.RegisterConfirm(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.NotNull(badRequestResult.Value);
        string json = badRequestResult.Value.ToString() ?? "";
        Assert.Contains("Mã OTP không chính xác", json);
    }

    [Fact]
    public async Task RegisterConfirm_WithExpiredOtp_ReturnsBadRequestExpired()
    {
        // Arrange
        string email = "test_expired_otp@outbreak.local";
        // OTP đã hết hạn 10 phút trước
        _fakeAuthService.SetOtp(email, "333444", DateTime.UtcNow.AddMinutes(-10), isUsed: false);

        var request = new RegisterConfirmRequest(email, "StrongPass123!", "PlayerTwo", "333444");

        // Act
        var result = await _authController.RegisterConfirm(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.NotNull(badRequestResult.Value);
        string json = badRequestResult.Value.ToString() ?? "";
        Assert.Contains("Mã OTP đã hết hạn", json);
    }

    [Fact]
    public async Task RegisterConfirm_WithAlreadyUsedOtp_ReturnsBadRequestAlreadyUsed()
    {
        // Arrange
        string email = "test_used_otp@outbreak.local";
        _fakeAuthService.SetOtp(email, "555666", DateTime.UtcNow.AddMinutes(5), isUsed: true); // Đã sử dụng

        var request = new RegisterConfirmRequest(email, "StrongPass123!", "PlayerThree", "555666");

        // Act
        var result = await _authController.RegisterConfirm(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.NotNull(badRequestResult.Value);
        string json = badRequestResult.Value.ToString() ?? "";
        Assert.Contains("Mã OTP này đã được sử dụng", json);
    }

    [Fact]
    public async Task RegisterSendOtp_RepeatedWithinCooldown_ReturnsBadRequestCooldownError()
    {
        // Arrange
        string email = "spam_test@outbreak.local";
        var request = new RegisterSendOtpRequest(email, "SpamTester");

        // Act 1: Lần 1 gửi thành công
        var firstResult = await _authController.RegisterSendOtp(request);
        Assert.IsType<OkObjectResult>(firstResult);

        // Act 2: Gửi lại ngay lập tức trong vòng 60 giây
        var secondResult = await _authController.RegisterSendOtp(request);

        // Assert: Bị chặn với lỗi Rate Limit / Cooldown
        var badRequest = Assert.IsType<BadRequestObjectResult>(secondResult);
        Assert.NotNull(badRequest.Value);
        string message = badRequest.Value.ToString() ?? "";
        Assert.Contains("Vui lòng đợi thêm", message);
    }

    [Theory]
    [InlineData(nameof(AuthController.RegisterSendOtp), "auth-otp")]
    [InlineData(nameof(AuthController.RegisterConfirm), "auth-otp")]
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
    public async Task RegisterSendOtp_WithEmptyEmail_ReturnsBadRequest()
    {
        var result = await _authController.RegisterSendOtp(new RegisterSendOtpRequest("   ", "Player"));
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("Email không được để trống", badRequest.Value?.ToString() ?? "");
    }

    [Fact]
    public async Task Verify_WithEmptyIdToken_ReturnsBadRequest()
    {
        var result = await _authController.Verify(new AuthVerifyRequest(""));
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("idToken is required", badRequest.Value?.ToString() ?? "");
    }
}


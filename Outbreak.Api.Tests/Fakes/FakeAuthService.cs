using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Outbreak.Api.DTOs.Auth;
using Outbreak.Api.Services;

namespace Outbreak.Api.Tests.Fakes;

public class FakeAuthUser
{
    public string Uid { get; set; } = Guid.NewGuid().ToString("N");
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = "Player";
    public bool IsBanned { get; set; } = false;
    public string ActiveSessionId { get; set; } = Guid.NewGuid().ToString("N");
}

public class FakeAuthService : IAuthService
{
    public ConcurrentDictionary<string, FakeAuthUser> Users { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<string, string> LastIssuedOtps { get; } = new(StringComparer.OrdinalIgnoreCase);

    private readonly MemoryOtpStore _otpStore = new(new MemoryCache(new MemoryCacheOptions()));

    public void AddUser(string email, string password, string username, string role = "Player", bool isBanned = false, string? uid = null)
    {
        var user = new FakeAuthUser
        {
            Uid = uid ?? Guid.NewGuid().ToString("N"),
            Email = email.Trim().ToLowerInvariant(),
            Password = password,
            Username = username,
            Role = role,
            IsBanned = isBanned
        };
        Users[user.Email] = user;
    }

    public Task<UserProfileDto?> GetProfileAsync(string uid)
    {
        foreach (var user in Users.Values)
        {
            if (user.Uid == uid)
                return Task.FromResult<UserProfileDto?>(new UserProfileDto(
                    user.Uid, user.Username, user.Email,
                    AuthSecurityHelper.BuildDefaultAvatarUrl(user.Username),
                    false, user.ActiveSessionId, user.Role, user.IsBanned));
        }
        return Task.FromResult<UserProfileDto?>(null);
    }

    public Task<(bool Success, int StatusCode, string Message, string? Username)> UpdateUsernameAsync(string uid, string? username)
    {
        var (valid, err) = AuthSecurityHelper.ValidateUsername(username, required: true);
        if (!valid) return Task.FromResult<(bool, int, string, string?)>((false, 400, err, null));

        string normalized = AuthSecurityHelper.NormalizeUsername(username);
        string key = AuthSecurityHelper.ToUsernameKey(normalized);
        foreach (var u in Users.Values)
        {
            if (u.Uid != uid && AuthSecurityHelper.ToUsernameKey(u.Username) == key)
                return Task.FromResult<(bool, int, string, string?)>((false, 409, UsernameReservation.DuplicateMessage, null));
        }

        foreach (var u in Users.Values)
        {
            if (u.Uid == uid)
            {
                u.Username = normalized;
                return Task.FromResult<(bool, int, string, string?)>((true, 200, "OK", normalized));
            }
        }
        return Task.FromResult<(bool, int, string, string?)>((false, 404, "Not found", null));
    }

    public Task<(bool Success, string Message)> SendRegisterOtpAsync(RegisterSendOtpRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        if (!AuthSecurityHelper.IsValidEmail(email))
            return Task.FromResult((false, "Địa chỉ email không hợp lệ."));

        var (usernameValid, usernameError) = AuthSecurityHelper.ValidateOptionalUsername(request.Username);
        if (!usernameValid)
            return Task.FromResult((false, usernameError));

        if (Users.ContainsKey(email))
            return Task.FromResult((false, "Email này đã được đăng ký tài khoản. Vui lòng chuyển sang tab Đăng Nhập."));

        var issued = _otpStore.IssueOtp(email, OtpPurpose.Register);
        if (!issued.Success || string.IsNullOrEmpty(issued.Otp))
            return Task.FromResult((false, issued.ErrorMessage));

        LastIssuedOtps[$"{OtpPurpose.Register}:{email}"] = issued.Otp;
        return Task.FromResult((true, "Mã OTP đã được gửi đến email của bạn. Vui lòng kiểm tra hộp thư."));
    }

    public Task<(bool Success, string Message, LoginResponse? Data)> ConfirmRegisterAsync(RegisterConfirmRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        if (!AuthSecurityHelper.IsValidEmail(email))
            return Task.FromResult<(bool, string, LoginResponse?)>((false, "Địa chỉ email không hợp lệ.", null));

        var (passwordValid, passwordError) = AuthSecurityHelper.ValidatePassword(request.Password);
        if (!passwordValid)
            return Task.FromResult<(bool, string, LoginResponse?)>((false, passwordError, null));

        string otp = (request.Otp ?? string.Empty).Trim();
        if (!AuthSecurityHelper.IsValidOtpFormat(otp))
            return Task.FromResult<(bool, string, LoginResponse?)>((false, "Mã OTP phải gồm 6 chữ số.", null));

        var verification = _otpStore.VerifyAndConsume(email, OtpPurpose.Register, otp);
        if (!verification.Success)
            return Task.FromResult<(bool, string, LoginResponse?)>((false, verification.ErrorMessage, null));

        string username = string.IsNullOrWhiteSpace(request.Username)
            ? AuthSecurityHelper.DeriveUsername(email)
            : request.Username.Trim();

        AddUser(email, request.Password, username);
        var user = Users[email];

        var profile = new UserProfileDto(
            Uid: user.Uid,
            Username: user.Username,
            Email: user.Email,
            AvatarUrl: AuthSecurityHelper.BuildDefaultAvatarUrl(user.Username),
            IsNewUser: true,
            SessionId: user.ActiveSessionId,
            Role: user.Role,
            IsBanned: user.IsBanned
        );

        var response = new LoginResponse($"fake-jwt-token-{user.Uid}", profile);
        return Task.FromResult<(bool, string, LoginResponse?)>((true, "Đăng ký tài khoản thành công!", response));
    }

    public Task<(bool Success, string Message)> SendForgotPasswordOtpAsync(ForgotPasswordSendOtpRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        if (!AuthSecurityHelper.IsValidEmail(email))
            return Task.FromResult((false, "Địa chỉ email không hợp lệ."));

        if (!Users.TryGetValue(email, out var user))
            return Task.FromResult((false, "Tài khoản với email này không tồn tại."));

        if (user.IsBanned)
            return Task.FromResult((false, AccountBannedException.DefaultMessage));

        var issued = _otpStore.IssueOtp(email, OtpPurpose.ResetPassword);
        if (!issued.Success || string.IsNullOrEmpty(issued.Otp))
            return Task.FromResult((false, issued.ErrorMessage));

        LastIssuedOtps[$"{OtpPurpose.ResetPassword}:{email}"] = issued.Otp;
        return Task.FromResult((true, "Mã OTP đặt lại mật khẩu đã được gửi đến email của bạn."));
    }

    public Task<(bool Success, string Message)> ConfirmForgotPasswordAsync(ForgotPasswordConfirmRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        if (!AuthSecurityHelper.IsValidEmail(email))
            return Task.FromResult((false, "Địa chỉ email không hợp lệ."));

        var (passwordValid, passwordError) = AuthSecurityHelper.ValidatePassword(request.NewPassword);
        if (!passwordValid)
            return Task.FromResult((false, passwordError));

        string otp = (request.Otp ?? string.Empty).Trim();
        if (!AuthSecurityHelper.IsValidOtpFormat(otp))
            return Task.FromResult((false, "Mã OTP phải gồm 6 chữ số."));

        if (!Users.TryGetValue(email, out var user))
            return Task.FromResult((false, "Tài khoản với email này không tồn tại."));

        if (user.IsBanned)
            return Task.FromResult((false, AccountBannedException.DefaultMessage));

        var verification = _otpStore.VerifyAndConsume(email, OtpPurpose.ResetPassword, otp);
        if (!verification.Success)
            return Task.FromResult((false, verification.ErrorMessage));

        user.Password = request.NewPassword;
        return Task.FromResult((true, "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập bằng mật khẩu mới."));
    }

    public Task<(bool Success, string Message, LoginResponse? Data)> LoginWithEmailPasswordAsync(LoginRequest request)
    {
        string email = request.Email?.Trim().ToLowerInvariant() ?? "";
        string password = request.Password ?? "";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return Task.FromResult<(bool, string, LoginResponse?)>((false, "Email và mật khẩu không được để trống.", null));
        }

        if (!Users.TryGetValue(email, out var user))
        {
            return Task.FromResult<(bool, string, LoginResponse?)>((false, "Tài khoản không tồn tại.", null));
        }

        if (user.Password != password)
        {
            return Task.FromResult<(bool, string, LoginResponse?)>((false, "Mật khẩu không chính xác.", null));
        }

        if (user.IsBanned)
        {
            return Task.FromResult<(bool, string, LoginResponse?)>((false, "Tài khoản này đã bị khóa.", null));
        }

        user.ActiveSessionId = Guid.NewGuid().ToString("N");
        var profile = new UserProfileDto(
            Uid: user.Uid,
            Username: user.Username,
            Email: user.Email,
            AvatarUrl: $"https://api.dicebear.com/7.x/pixel-art/svg?seed={Uri.EscapeDataString(user.Username)}",
            IsNewUser: false,
            SessionId: user.ActiveSessionId,
            Role: user.Role,
            IsBanned: user.IsBanned
        );

        var loginResponse = new LoginResponse(
            IdToken: $"fake-jwt-token-{user.Uid}",
            Profile: profile
        );

        return Task.FromResult<(bool, string, LoginResponse?)>((true, "Đăng nhập thành công!", loginResponse));
    }

    public Task<UserProfileDto> VerifyAndUpsertAsync(string idToken)
    {
        if (string.Equals(idToken, "banned-token", StringComparison.Ordinal))
        {
            throw new AccountBannedException();
        }

        var profile = new UserProfileDto("test-uid", "TestUser", "test@outbreak.local", "", false, "session-1");
        return Task.FromResult(profile);
    }

    public Task<UserProfileDto> LoginWithGoogleAsync(string idToken)
    {
        if (string.Equals(idToken, "banned-google-token", StringComparison.Ordinal))
        {
            throw new AccountBannedException();
        }

        var profile = new UserProfileDto("google-uid", "GoogleUser", "google@outbreak.local", "", false, "session-google");
        return Task.FromResult(profile);
    }
}

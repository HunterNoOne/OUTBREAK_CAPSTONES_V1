using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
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

public class FakeOtpRecord
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
    public string? Username { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(5);
    public bool IsUsed { get; set; } = false;
}

public class FakeAuthService : IAuthService
{
    public ConcurrentDictionary<string, FakeAuthUser> Users { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<string, FakeOtpRecord> OtpStore { get; } = new(StringComparer.OrdinalIgnoreCase);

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

    public void SetOtp(string email, string otp, DateTime expiresAt, bool isUsed = false, string? username = null)
    {
        email = email.Trim().ToLowerInvariant();
        OtpStore[email] = new FakeOtpRecord
        {
            Email = email,
            Otp = otp,
            Username = username,
            ExpiresAt = expiresAt,
            IsUsed = isUsed
        };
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

    public Task<(bool Success, string Message)> SendRegistrationOtpAsync(string email, string? username)
    {
        email = email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return Task.FromResult((false, "Địa chỉ email không hợp lệ."));
        }

        if (Users.ContainsKey(email))
        {
            return Task.FromResult((false, "Email này đã được đăng ký tài khoản. Vui lòng chuyển sang tab Đăng Nhập."));
        }

        if (OtpStore.TryGetValue(email, out var existingRecord))
        {
            var diff = DateTime.UtcNow - existingRecord.CreatedAt;
            if (diff < TimeSpan.FromSeconds(60))
            {
                int waitSec = (int)Math.Ceiling(60 - diff.TotalSeconds);
                return Task.FromResult((false, $"Vui lòng đợi thêm {waitSec} giây trước khi yêu cầu mã OTP mới."));
            }
        }

        string otp = "123456";
        SetOtp(email, otp, DateTime.UtcNow.AddMinutes(5), isUsed: false, username: username);

        return Task.FromResult((true, "Mã xác thực OTP đã được gửi đến email của bạn. Vui lòng kiểm tra hộp thư (hoặc console)."));
    }

    public Task<(bool Success, string Message, UserProfileDto? Profile)> ConfirmRegistrationAsync(RegisterConfirmRequest request)
    {
        string email = request.Email?.Trim().ToLowerInvariant() ?? "";
        string otp = request.Otp?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Task.FromResult<(bool, string, UserProfileDto?)>((false, "Email và mật khẩu không được để trống.", null));
        }

        if (request.Password.Length < 6)
        {
            return Task.FromResult<(bool, string, UserProfileDto?)>((false, "Mật khẩu phải có ít nhất 6 ký tự.", null));
        }

        if (string.IsNullOrWhiteSpace(otp) || otp.Length != 6)
        {
            return Task.FromResult<(bool, string, UserProfileDto?)>((false, "Mã OTP phải gồm 6 chữ số.", null));
        }

        if (!OtpStore.TryGetValue(email, out var record))
        {
            return Task.FromResult<(bool, string, UserProfileDto?)>((false, "Không tìm thấy yêu cầu OTP cho email này. Vui lòng bấm 'Gửi mã OTP' trước.", null));
        }

        if (record.IsUsed)
        {
            return Task.FromResult<(bool, string, UserProfileDto?)>((false, "Mã OTP này đã được sử dụng. Vui lòng yêu cầu mã mới.", null));
        }

        if (DateTime.UtcNow > record.ExpiresAt)
        {
            return Task.FromResult<(bool, string, UserProfileDto?)>((false, "Mã OTP đã hết hạn (quá 5 phút). Vui lòng gửi lại mã OTP mới.", null));
        }

        if (record.Otp != otp)
        {
            return Task.FromResult<(bool, string, UserProfileDto?)>((false, "Mã OTP không chính xác. Vui lòng kiểm tra lại.", null));
        }

        record.IsUsed = true;
        string username = string.IsNullOrWhiteSpace(request.Username) ? email.Split('@')[0] : request.Username.Trim();
        string uid = Guid.NewGuid().ToString("N");
        string sessionId = Guid.NewGuid().ToString("N");

        AddUser(email, request.Password, username, role: "Player", isBanned: false, uid: uid);

        var profile = new UserProfileDto(
            Uid: uid,
            Username: username,
            Email: email,
            AvatarUrl: $"https://api.dicebear.com/7.x/pixel-art/svg?seed={Uri.EscapeDataString(username)}",
            IsNewUser: true,
            SessionId: sessionId,
            Role: "Player",
            IsBanned: false
        );

        return Task.FromResult<(bool, string, UserProfileDto?)>((true, "Đăng ký thành công!", profile));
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

    public Task<ValidateSessionResponse> ValidateSessionAsync(ValidateSessionRequest request)
    {
        var user = Users.Values.FirstOrDefault(u => string.Equals(u.Uid, request.Uid, StringComparison.Ordinal));
        if (user == null)
        {
            return Task.FromResult(new ValidateSessionResponse(false, "Người dùng không tồn tại."));
        }

        if (user.IsBanned)
        {
            return Task.FromResult(new ValidateSessionResponse(false, "Tài khoản của bạn đã bị khóa.", "banned"));
        }

        if (!string.Equals(user.ActiveSessionId, request.SessionId, StringComparison.Ordinal))
        {
            return Task.FromResult(new ValidateSessionResponse(false, "Tài khoản của bạn đã được đăng nhập từ một thiết bị khác.", "session_mismatch"));
        }

        return Task.FromResult(new ValidateSessionResponse(true, "Session valid."));
    }
}

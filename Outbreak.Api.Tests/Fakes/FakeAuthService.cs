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

public class FakeAuthService : IAuthService
{
    public ConcurrentDictionary<string, FakeAuthUser> Users { get; } = new(StringComparer.OrdinalIgnoreCase);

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

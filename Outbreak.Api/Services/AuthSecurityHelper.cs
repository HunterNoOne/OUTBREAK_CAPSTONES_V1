using System.Net.Mail;
using System.Text.RegularExpressions;
using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;

namespace Outbreak.Api.Services;

public static partial class AuthSecurityHelper
{
    public const int MinPasswordLength    = 6;
    public const int MaxPasswordLength    = 128;
    public const int MinUsernameLength    = 3;
    public const int MaxUsernameLength    = 32;

    [GeneratedRegex(@"^[a-zA-Z0-9_\- ]+$", RegexOptions.Compiled)]
    private static partial Regex UsernameAllowedRegex();

    public static string NormalizeEmail(string? email)
        => (email ?? string.Empty).Trim().ToLowerInvariant();

    public static bool IsValidEmail(string? email)
    {
        string normalized = NormalizeEmail(email);
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 254)
            return false;

        if (normalized.Any(char.IsWhiteSpace))
            return false;

        if (!MailAddress.TryCreate(normalized, out var parsed))
            return false;

        if (!string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase))
            return false;

        int atIdx = normalized.IndexOf('@');
        if (atIdx <= 0 || atIdx >= normalized.Length - 1)
            return false;

        string domain = normalized[(atIdx + 1)..];
        if (!domain.Contains('.') || domain.StartsWith('.') || domain.EndsWith('.') || domain.Contains(".."))
            return false;

        return true;
    }

    public static (bool IsValid, string ErrorMessage) ValidatePassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
            return (false, "Email và mật khẩu không được để trống.");

        if (password.Length < MinPasswordLength)
            return (false, $"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự.");

        if (password.Length > MaxPasswordLength)
            return (false, $"Mật khẩu không được vượt quá {MaxPasswordLength} ký tự.");

        return (true, string.Empty);
    }

    public static (bool IsValid, string ErrorMessage) ValidateOptionalUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return (true, string.Empty);

        string trimmed = username.Trim();
        if (trimmed.Length < MinUsernameLength || trimmed.Length > MaxUsernameLength)
            return (false, $"Tên hiển thị phải từ {MinUsernameLength} đến {MaxUsernameLength} ký tự.");

        if (!UsernameAllowedRegex().IsMatch(trimmed))
            return (false, "Tên hiển thị chỉ được chứa chữ cái không dấu, số, khoảng trắng, '_' hoặc '-'.");

        return (true, string.Empty);
    }

    public static string DeriveUsername(string email)
    {
        string normalized = NormalizeEmail(email);
        return normalized.Contains('@') ? normalized[..normalized.IndexOf('@')] : normalized;
    }

    public static string BuildDefaultAvatarUrl(string displayName)
        => $"https://api.dicebear.com/7.x/pixel-art/svg?seed={Uri.EscapeDataString(displayName)}";

    public static Dictionary<string, object> CreateDefaultUserDocument(
        string uid,
        string username,
        string email,
        string? avatarUrl,
        string activeSessionId,
        string provider)
    {
        string safeUsername = string.IsNullOrWhiteSpace(username) ? DeriveUsername(email) : username.Trim();
        string resolvedAvatar = string.IsNullOrWhiteSpace(avatarUrl)
            ? BuildDefaultAvatarUrl(safeUsername)
            : avatarUrl;
        Timestamp now = Timestamp.GetCurrentTimestamp();

        return new Dictionary<string, object>
        {
            ["uid"]             = uid,
            ["username"]        = safeUsername,
            ["email"]           = NormalizeEmail(email),
            ["avatarUrl"]       = resolvedAvatar,
            ["coins"]           = 1000,
            ["unlockedMaps"]    = new List<int> { 0 },
            ["totalMatches"]    = 0,
            ["totalWins"]       = 0,
            ["role"]            = "Player",
            ["isBanned"]        = false,
            ["createdAt"]       = now,
            ["lastLoginAt"]     = now,
            ["activeSessionId"] = activeSessionId,
            ["provider"]        = provider,
        };
    }

    public static string MapFirebaseAuthError(FirebaseAuthException ex)
        => MapFirebaseAuthErrorCode(ex.AuthErrorCode);

    public static string MapFirebaseAuthErrorCode(AuthErrorCode? code) => code switch
    {
        AuthErrorCode.EmailAlreadyExists => "Email này đã được đăng ký tài khoản. Vui lòng chuyển sang tab Đăng Nhập.",
        AuthErrorCode.UidAlreadyExists   => "Tài khoản này đã tồn tại trong hệ thống.",
        AuthErrorCode.InvalidIdToken or AuthErrorCode.ExpiredIdToken or AuthErrorCode.RevokedIdToken
                                         => "Phiên xác thực không hợp lệ hoặc đã hết hạn.",
        _                                => "Đăng ký tài khoản thất bại. Vui lòng thử lại sau."
    };
}

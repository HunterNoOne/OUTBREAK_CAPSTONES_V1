using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;

namespace Outbreak.Api.Services;

public static partial class AuthSecurityHelper
{
    public const int OtpLength            = 6;
    public const int MaxOtpFailedAttempts = 5;
    public const int OtpExpiryMinutes     = 5;
    public const int OtpCooldownSeconds   = 60;
    public const int MinPasswordLength    = 6;
    public const int MaxPasswordLength    = 128;
    public const int MinUsernameLength    = 3;
    public const int MaxUsernameLength    = 20;

    private static readonly HashSet<string> ReservedUsernames = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "administrator", "system", "mod", "moderator", "gm", "outbreak", "guest", "support", "staff"
    };

    [GeneratedRegex(@"^[a-zA-Z0-9_\- ]+$", RegexOptions.Compiled)]
    private static partial Regex UsernameAllowedRegex();

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiWhitespaceRegex();

    public static string NormalizeUsername(string? username)
        => MultiWhitespaceRegex().Replace((username ?? string.Empty).Trim(), " ");

    public static string ToUsernameKey(string? username)
        => NormalizeUsername(username).ToLowerInvariant();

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

    public static string GenerateNumericOtp(int length = OtpLength)
    {
        if (length <= 0)
            throw new ArgumentOutOfRangeException(nameof(length), "OTP length must be positive.");

        char[] digits = new char[length];
        for (int i = 0; i < length; i++)
        {
            digits[i] = (char)('0' + RandomNumberGenerator.GetInt32(0, 10));
        }

        return new string(digits);
    }

    public static bool VerifyOtpConstantTime(string? candidateOtp, string? expectedOtp)
    {
        if (string.IsNullOrEmpty(candidateOtp) || string.IsNullOrEmpty(expectedOtp))
            return false;

        byte[] candidateBytes = Encoding.UTF8.GetBytes(candidateOtp);
        byte[] expectedBytes  = Encoding.UTF8.GetBytes(expectedOtp);

        return candidateBytes.Length == expectedBytes.Length
            && CryptographicOperations.FixedTimeEquals(candidateBytes, expectedBytes);
    }

    public static bool IsValidOtpFormat(string? otp, int expectedLength = OtpLength)
    {
        if (string.IsNullOrEmpty(otp) || otp.Length != expectedLength)
            return false;

        foreach (char ch in otp)
        {
            if (ch < '0' || ch > '9')
                return false;
        }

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

    public static (bool IsValid, string ErrorMessage) ValidateUsername(string? username, bool required = true)
    {
        string normalized = NormalizeUsername(username);
        if (string.IsNullOrEmpty(normalized))
            return required
                ? (false, "Tên hiển thị không được để trống.")
                : (true, string.Empty);

        if (normalized.Length < MinUsernameLength || normalized.Length > MaxUsernameLength)
            return (false, $"Tên hiển thị phải từ {MinUsernameLength} đến {MaxUsernameLength} ký tự.");

        if (!UsernameAllowedRegex().IsMatch(normalized))
            return (false, "Tên hiển thị chỉ được chứa chữ cái không dấu, số, khoảng trắng, '_' hoặc '-'.");

        if (ReservedUsernames.Contains(normalized))
            return (false, "Tên hiển thị này đã được hệ thống giữ lại, vui lòng chọn tên khác.");

        return (true, string.Empty);
    }

    public static (bool IsValid, string ErrorMessage) ValidateOptionalUsername(string? username)
        => ValidateUsername(username, required: false);

    public static string SanitizeUsernameSeed(string? rawSeed)
    {
        string raw = (rawSeed ?? string.Empty).Trim();
        if (raw.Contains('@')) raw = raw[..raw.IndexOf('@')];
        string cleaned = Regex.Replace(raw, @"[^a-zA-Z0-9_\- ]", "");
        cleaned = NormalizeUsername(cleaned);
        if (cleaned.Length > MaxUsernameLength) cleaned = cleaned[..MaxUsernameLength].Trim();
        if (cleaned.Length < MinUsernameLength || ReservedUsernames.Contains(cleaned))
            cleaned = "player";
        return cleaned;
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
        string safeUsername = string.IsNullOrWhiteSpace(username) ? SanitizeUsernameSeed(email) : NormalizeUsername(username);
        string resolvedAvatar = string.IsNullOrWhiteSpace(avatarUrl)
            ? BuildDefaultAvatarUrl(safeUsername)
            : avatarUrl;
        Timestamp now = Timestamp.GetCurrentTimestamp();

        return new Dictionary<string, object>
        {
            ["uid"]             = uid,
            ["username"]        = safeUsername,
            ["usernameLower"]   = ToUsernameKey(safeUsername),
            ["email"]           = NormalizeEmail(email),
            ["avatarUrl"]       = resolvedAvatar,
            ["coins"]           = 0,
            ["unlockedMaps"]    = new List<int> { 0 },
            ["unlockedCharacters"] = new List<string> { "kane" },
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

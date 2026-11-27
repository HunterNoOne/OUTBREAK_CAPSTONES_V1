using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;

namespace Outbreak.Api.Services;

/// <summary>
/// Pure, testable security, validation, and canonical user schema helpers for authentication and registration.
/// </summary>
public static partial class AuthSecurityHelper
{
    public const int MaxOtpFailedAttempts = 5;
    public const int OtpExpiryMinutes     = 5;
    public const int OtpCooldownSeconds   = 60;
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

    /// <summary>
    /// Produces a Firestore-safe deterministic document ID from a normalized email address using SHA-256 hex.
    /// </summary>
    public static string GetEmailOtpDocId(string email)
    {
        string normalized = NormalizeEmail(email);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Generates a cryptographically secure 6-digit OTP in [100000, 999999].
    /// </summary>
    public static string GenerateOtp()
        => RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");

    public static string GenerateOtpSalt()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

    public static string HashOtp(string otp, string salt)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{salt}:{otp}"));
        return Convert.ToBase64String(hash);
    }

    public static bool VerifyOtpHash(string candidateOtp, string? salt, string? expectedHashBase64)
    {
        if (string.IsNullOrEmpty(candidateOtp) || string.IsNullOrEmpty(salt) || string.IsNullOrEmpty(expectedHashBase64))
            return false;

        try
        {
            byte[] expectedBytes = Convert.FromBase64String(expectedHashBase64);
            byte[] actualBytes   = SHA256.HashData(Encoding.UTF8.GetBytes($"{salt}:{candidateOtp}"));
            return expectedBytes.Length == actualBytes.Length
                && CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static bool IsValidOtpFormat(string? otp)
    {
        if (string.IsNullOrEmpty(otp) || otp.Length != 6)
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

    /// <summary>
    /// Builds the canonical Firestore document for a newly created user across all registration/upsert flows.
    /// </summary>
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

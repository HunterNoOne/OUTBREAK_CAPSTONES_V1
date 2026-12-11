using Microsoft.Extensions.Caching.Memory;

namespace Outbreak.Api.Services;

public sealed class MemoryOtpStore : IOtpStore
{
    private sealed class OtpEntry
    {
        public string Code { get; init; } = string.Empty;
        public DateTimeOffset ExpiresAtUtc { get; init; }
        public DateTimeOffset CooldownUntilUtc { get; init; }
        public int FailedAttempts { get; set; }
    }

    private readonly IMemoryCache _cache;
    private readonly TimeProvider _timeProvider;
    private readonly object _syncLock = new();

    public MemoryOtpStore(IMemoryCache cache, TimeProvider? timeProvider = null)
    {
        _cache = cache;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public OtpIssueResult IssueOtp(string email, OtpPurpose purpose)
    {
        string key = BuildCacheKey(email, purpose);
        DateTimeOffset now = _timeProvider.GetUtcNow();

        lock (_syncLock)
        {
            if (_cache.TryGetValue(key, out OtpEntry? existing) && existing is not null)
            {
                if (now < existing.CooldownUntilUtc)
                {
                    int remaining = Math.Max(1, (int)Math.Ceiling((existing.CooldownUntilUtc - now).TotalSeconds));
                    return new OtpIssueResult(
                        false,
                        null,
                        remaining,
                        $"Vui lòng chờ {remaining} giây trước khi yêu cầu mã OTP mới.");
                }
            }

            string otp = AuthSecurityHelper.GenerateNumericOtp();
            DateTimeOffset expiresAt = now.AddMinutes(AuthSecurityHelper.OtpExpiryMinutes);
            DateTimeOffset cooldownUntil = now.AddSeconds(AuthSecurityHelper.OtpCooldownSeconds);

            var entry = new OtpEntry
            {
                Code = otp,
                ExpiresAtUtc = expiresAt,
                CooldownUntilUtc = cooldownUntil,
                FailedAttempts = 0
            };

            _cache.Set(key, entry, TimeSpan.FromMinutes(AuthSecurityHelper.OtpExpiryMinutes));
            return new OtpIssueResult(true, otp, 0, string.Empty);
        }
    }

    public OtpVerificationResult VerifyAndConsume(string email, OtpPurpose purpose, string candidateOtp)
    {
        string key = BuildCacheKey(email, purpose);
        DateTimeOffset now = _timeProvider.GetUtcNow();

        lock (_syncLock)
        {
            if (!_cache.TryGetValue(key, out OtpEntry? entry) || entry is null)
            {
                return new OtpVerificationResult(false, "Mã OTP không tồn tại hoặc đã hết hạn. Vui lòng yêu cầu mã mới.");
            }

            if (now > entry.ExpiresAtUtc)
            {
                _cache.Remove(key);
                return new OtpVerificationResult(false, "Mã OTP đã hết hạn. Vui lòng yêu cầu mã mới.");
            }

            if (AuthSecurityHelper.VerifyOtpConstantTime(candidateOtp, entry.Code))
            {
                _cache.Remove(key);
                return new OtpVerificationResult(true, string.Empty);
            }

            entry.FailedAttempts++;
            if (entry.FailedAttempts >= AuthSecurityHelper.MaxOtpFailedAttempts)
            {
                _cache.Remove(key);
                return new OtpVerificationResult(false, "Bạn đã nhập sai OTP quá nhiều lần. Vui lòng yêu cầu mã mới.");
            }

            int remainingAttempts = AuthSecurityHelper.MaxOtpFailedAttempts - entry.FailedAttempts;
            return new OtpVerificationResult(false, $"Mã OTP không chính xác. Còn {remainingAttempts} lần thử.");
        }
    }

    public void Remove(string email, OtpPurpose purpose)
    {
        string key = BuildCacheKey(email, purpose);
        lock (_syncLock)
        {
            _cache.Remove(key);
        }
    }

    private static string BuildCacheKey(string email, OtpPurpose purpose)
        => $"otp:{purpose}:{AuthSecurityHelper.NormalizeEmail(email)}";
}

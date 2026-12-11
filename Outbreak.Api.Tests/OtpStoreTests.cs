using System;
using Microsoft.Extensions.Caching.Memory;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class OtpStoreTests
{
    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;

        public FakeTimeProvider(DateTimeOffset startUtc) => _utcNow = startUtc;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }

    [Fact]
    public void IssueAndVerify_ValidOtp_SucceedsOnceAndConsumes()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
        var store = new MemoryOtpStore(cache, time);

        var issued = store.IssueOtp("Player@Outbreak.Local", OtpPurpose.Register);
        Assert.True(issued.Success);
        Assert.True(AuthSecurityHelper.IsValidOtpFormat(issued.Otp));

        var firstVerify = store.VerifyAndConsume("player@outbreak.local", OtpPurpose.Register, issued.Otp!);
        Assert.True(firstVerify.Success);

        var secondVerify = store.VerifyAndConsume("player@outbreak.local", OtpPurpose.Register, issued.Otp!);
        Assert.False(secondVerify.Success);
    }

    [Fact]
    public void IssueOtp_WithinCooldown_IsRejectedUntilCooldownExpires()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
        var store = new MemoryOtpStore(cache, time);

        var first = store.IssueOtp("cooldown@outbreak.local", OtpPurpose.Register);
        Assert.True(first.Success);

        time.Advance(TimeSpan.FromSeconds(20));
        var tooSoon = store.IssueOtp("cooldown@outbreak.local", OtpPurpose.Register);
        Assert.False(tooSoon.Success);
        Assert.InRange(tooSoon.RetryAfterSeconds, 39, 41);

        time.Advance(TimeSpan.FromSeconds(41));
        var afterCooldown = store.IssueOtp("cooldown@outbreak.local", OtpPurpose.Register);
        Assert.True(afterCooldown.Success);
        Assert.True(AuthSecurityHelper.IsValidOtpFormat(afterCooldown.Otp));
    }

    [Fact]
    public void VerifyAndConsume_AfterTtlExpires_Fails()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
        var store = new MemoryOtpStore(cache, time);

        var issued = store.IssueOtp("expiry@outbreak.local", OtpPurpose.ResetPassword);
        Assert.True(issued.Success);

        time.Advance(TimeSpan.FromMinutes(AuthSecurityHelper.OtpExpiryMinutes).Add(TimeSpan.FromSeconds(1)));

        var result = store.VerifyAndConsume("expiry@outbreak.local", OtpPurpose.ResetPassword, issued.Otp!);
        Assert.False(result.Success);
    }

    [Fact]
    public void VerifyAndConsume_ExceedingMaxFailedAttempts_InvalidatesOtp()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
        var store = new MemoryOtpStore(cache, time);

        var issued = store.IssueOtp("brute@outbreak.local", OtpPurpose.Register);
        Assert.True(issued.Success);
        string wrongOtp = issued.Otp == "000000" ? "999999" : "000000";

        for (int i = 0; i < AuthSecurityHelper.MaxOtpFailedAttempts; i++)
        {
            var attempt = store.VerifyAndConsume("brute@outbreak.local", OtpPurpose.Register, wrongOtp);
            Assert.False(attempt.Success);
        }

        var validAfterLockout = store.VerifyAndConsume("brute@outbreak.local", OtpPurpose.Register, issued.Otp!);
        Assert.False(validAfterLockout.Success);
    }

    [Fact]
    public void Purposes_AreIsolatedPerEmail()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
        var store = new MemoryOtpStore(cache, time);

        var regOtp = store.IssueOtp("dual@outbreak.local", OtpPurpose.Register);
        var resetOtp = store.IssueOtp("dual@outbreak.local", OtpPurpose.ResetPassword);

        Assert.True(regOtp.Success);
        Assert.True(resetOtp.Success);

        Assert.False(store.VerifyAndConsume("dual@outbreak.local", OtpPurpose.ResetPassword, regOtp.Otp == resetOtp.Otp ? "000000" : regOtp.Otp!).Success);
        Assert.True(store.VerifyAndConsume("dual@outbreak.local", OtpPurpose.Register, regOtp.Otp!).Success);
        Assert.True(store.VerifyAndConsume("dual@outbreak.local", OtpPurpose.ResetPassword, resetOtp.Otp!).Success);
    }

    [Fact]
    public void Remove_ClearsOtpAndCooldown()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
        var store = new MemoryOtpStore(cache, time);

        var first = store.IssueOtp("rollback@outbreak.local", OtpPurpose.Register);
        Assert.True(first.Success);

        store.Remove("rollback@outbreak.local", OtpPurpose.Register);

        var immediateRetry = store.IssueOtp("rollback@outbreak.local", OtpPurpose.Register);
        Assert.True(immediateRetry.Success);
    }
}

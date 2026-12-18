using System;
using System.Collections.Generic;
using FirebaseAdmin.Auth;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class AuthSecurityHelperTests
{
    [Theory]
    [InlineData("player@outbreak.local", true)]
    [InlineData("  Player.One+tag@Example.COM  ", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("@", false)]
    [InlineData("a@b", false)]
    [InlineData("a@b..com", false)]
    [InlineData("../users@evil", false)]
    [InlineData("bad email@example.com", false)]
    public void IsValidEmail_ValidatesCorrectly(string email, bool expected)
    {
        Assert.Equal(expected, AuthSecurityHelper.IsValidEmail(email));
    }

    [Theory]
    [InlineData("Strong123!", true)]
    [InlineData("123456", true)]
    [InlineData("12345", false)]
    [InlineData("", false)]
    [InlineData("      ", false)]
    public void ValidatePassword_EnforcesBounds(string password, bool expected)
    {
        var (isValid, _) = AuthSecurityHelper.ValidatePassword(password);
        Assert.Equal(expected, isValid);
    }

    [Fact]
    public void ValidatePassword_RejectsTooLongPassword()
    {
        var (isValid, _) = AuthSecurityHelper.ValidatePassword(new string('a', AuthSecurityHelper.MaxPasswordLength + 1));
        Assert.False(isValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("Survivor_01", true)]
    [InlineData("Agent-Zero 9", true)]
    [InlineData("ab", false)]
    [InlineData("<script>alert(1)</script>", false)]
    public void ValidateOptionalUsername_EnforcesLengthAndCharacters(string? username, bool expected)
    {
        var (isValid, _) = AuthSecurityHelper.ValidateOptionalUsername(username);
        Assert.Equal(expected, isValid);
    }

    [Fact]
    public void CreateDefaultUserDocument_ContainsAllCanonicalFields()
    {
        var doc = AuthSecurityHelper.CreateDefaultUserDocument(
            uid: "uid_123",
            username: "  AgentZero  ",
            email: "AgentZero@Outbreak.Local ",
            avatarUrl: null,
            activeSessionId: "sess_abc",
            provider: "password");

        Assert.Equal("uid_123", doc["uid"]);
        Assert.Equal("AgentZero", doc["username"]);
        Assert.Equal("agentzero@outbreak.local", doc["email"]);
        Assert.Contains("dicebear.com", (string)doc["avatarUrl"]);
        Assert.Equal(1000, doc["coins"]);
        Assert.Equal(new List<int> { 0 }, doc["unlockedMaps"]);
        Assert.Equal(0, doc["totalMatches"]);
        Assert.Equal(0, doc["totalWins"]);
        Assert.Equal("Player", doc["role"]);
        Assert.Equal(false, doc["isBanned"]);
        Assert.Equal("sess_abc", doc["activeSessionId"]);
        Assert.Equal("password", doc["provider"]);
        Assert.True(doc.ContainsKey("createdAt"));
        Assert.True(doc.ContainsKey("lastLoginAt"));
    }

    [Theory]
    [InlineData(AuthErrorCode.EmailAlreadyExists, "đã được đăng ký")]
    [InlineData(AuthErrorCode.UidAlreadyExists, "đã tồn tại")]
    [InlineData(AuthErrorCode.UnexpectedResponse, "thất bại")]
    [InlineData(null, "thất bại")]
    public void MapFirebaseAuthErrorCode_ReturnsSafeLocalizedMessage(AuthErrorCode? code, string expectedSubstring)
    {
        string msg = AuthSecurityHelper.MapFirebaseAuthErrorCode(code);
        Assert.Contains(expectedSubstring, msg);
        Assert.DoesNotContain("Firebase", msg, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GenerateNumericOtp_ReturnsSixDigitNumericString()
    {
        string otp = AuthSecurityHelper.GenerateNumericOtp();
        Assert.Equal(6, otp.Length);
        Assert.True(AuthSecurityHelper.IsValidOtpFormat(otp));
    }

    [Fact]
    public void GenerateNumericOtp_CustomLength_ReturnsExpectedLength()
    {
        string otp = AuthSecurityHelper.GenerateNumericOtp(8);
        Assert.Equal(8, otp.Length);
        Assert.True(AuthSecurityHelper.IsValidOtpFormat(otp, 8));
    }

    [Theory]
    [InlineData("123456", "123456", true)]
    [InlineData("123456", "654321", false)]
    [InlineData("123456", "12345", false)]
    [InlineData("", "123456", false)]
    [InlineData(null, "123456", false)]
    public void VerifyOtpConstantTime_MatchesExactStringsOnly(string? candidate, string? expected, bool shouldMatch)
    {
        Assert.Equal(shouldMatch, AuthSecurityHelper.VerifyOtpConstantTime(candidate, expected));
    }

    [Theory]
    [InlineData("000000", true)]
    [InlineData("987654", true)]
    [InlineData("12345", false)]
    [InlineData("1234567", false)]
    [InlineData("12345a", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidOtpFormat_ValidatesSixDigits(string? otp, bool expected)
    {
        Assert.Equal(expected, AuthSecurityHelper.IsValidOtpFormat(otp));
    }
}

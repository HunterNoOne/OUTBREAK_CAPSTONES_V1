using System;
using System.Collections.Generic;
using FirebaseAdmin.Auth;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class AuthSecurityHelperTests
{
    [Fact]
    public void GenerateOtp_AlwaysReturnsSixAsciiDigitsInRange()
    {
        for (int i = 0; i < 100; i++)
        {
            string otp = AuthSecurityHelper.GenerateOtp();
            Assert.True(AuthSecurityHelper.IsValidOtpFormat(otp), $"Invalid OTP generated: {otp}");
            int numeric = int.Parse(otp);
            Assert.InRange(numeric, 100000, 999999);
        }
    }

    [Fact]
    public void HashOtp_AndVerifyOtpHash_MatchesOnlyCorrectOtpAndSalt()
    {
        string otp  = "482910";
        string salt = AuthSecurityHelper.GenerateOtpSalt();
        string hash = AuthSecurityHelper.HashOtp(otp, salt);

        Assert.NotEqual(otp, hash);
        Assert.True(AuthSecurityHelper.VerifyOtpHash(otp, salt, hash));
        Assert.False(AuthSecurityHelper.VerifyOtpHash("482911", salt, hash));
        Assert.False(AuthSecurityHelper.VerifyOtpHash(otp, AuthSecurityHelper.GenerateOtpSalt(), hash));
        Assert.False(AuthSecurityHelper.VerifyOtpHash(otp, salt, "not-valid-base64!!!"));
        Assert.False(AuthSecurityHelper.VerifyOtpHash("", salt, hash));
    }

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

    [Fact]
    public void GetEmailOtpDocId_IsDeterministicSafeHexAndCaseInsensitive()
    {
        string id1 = AuthSecurityHelper.GetEmailOtpDocId("  Player@Outbreak.Local ");
        string id2 = AuthSecurityHelper.GetEmailOtpDocId("player@outbreak.local");

        Assert.Equal(id1, id2);
        Assert.Equal(64, id1.Length);
        Assert.DoesNotContain("/", id1);
        Assert.DoesNotContain(".", id1);
        Assert.All(id1, ch => Assert.True((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f')));
    }

    [Theory]
    [InlineData("123456", true)]
    [InlineData("000000", true)]
    [InlineData("12345", false)]
    [InlineData("1234567", false)]
    [InlineData("12345a", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidOtpFormat_RequiresSixAsciiDigits(string? otp, bool expected)
    {
        Assert.Equal(expected, AuthSecurityHelper.IsValidOtpFormat(otp));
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
}

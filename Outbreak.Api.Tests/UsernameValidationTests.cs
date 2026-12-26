using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class UsernameValidationTests
{
    [Theory]
    [InlineData("  Nguyen   A  ", "Nguyen A", "nguyen a")]
    [InlineData("Kane_01", "Kane_01", "kane_01")]
    public void NormalizeAndKey_CollapseWhitespaceAndLowercase(string raw, string expectedNorm, string expectedKey)
    {
        Assert.Equal(expectedNorm, AuthSecurityHelper.NormalizeUsername(raw));
        Assert.Equal(expectedKey, AuthSecurityHelper.ToUsernameKey(raw));
    }

    [Theory]
    [InlineData("abc", true)]
    [InlineData("Player_2026-A", true)]
    [InlineData("ab", false)]                      // too short (<3)
    [InlineData("123456789012345678901", false)]   // too long (>20)
    [InlineData("Triệu", false)]                   // non-ASCII
    [InlineData("admin", false)]                   // reserved
    [InlineData("  SYSTEM  ", false)]              // reserved case-insensitive
    [InlineData("Outbreak", false)]                // reserved
    [InlineData("name@123", false)]                // disallowed symbol
    public void ValidateUsername_EnforcesUnifiedRules(string input, bool expectedValid)
    {
        var (isValid, _) = AuthSecurityHelper.ValidateUsername(input, required: true);
        Assert.Equal(expectedValid, isValid);
    }

    [Theory]
    [InlineData("leductrieu01@gmail.com", "leductrieu01")]
    [InlineData("admin@gmail.com", "player")]
    [InlineData("a@b.com", "player")]
    [InlineData("Triệu Nguyễn!", "Triu Nguyn")]
    public void SanitizeUsernameSeed_ProducesValidAsciiBase(string seed, string expected)
    {
        Assert.Equal(expected, AuthSecurityHelper.SanitizeUsernameSeed(seed));
    }
}

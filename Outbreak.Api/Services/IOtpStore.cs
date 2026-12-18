namespace Outbreak.Api.Services;

public readonly record struct OtpIssueResult(bool Success, string? Otp, int RetryAfterSeconds, string ErrorMessage);

public readonly record struct OtpVerificationResult(bool Success, string ErrorMessage);

public interface IOtpStore
{
    OtpIssueResult IssueOtp(string email, OtpPurpose purpose);
    OtpVerificationResult VerifyAndConsume(string email, OtpPurpose purpose, string candidateOtp);
    void Remove(string email, OtpPurpose purpose);
}

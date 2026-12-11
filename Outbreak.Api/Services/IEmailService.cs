namespace Outbreak.Api.Services;

public interface IEmailService
{
    Task<bool> SendOtpEmailAsync(
        string toEmail,
        string otp,
        OtpPurpose purpose = OtpPurpose.Register,
        string? username = null);
}

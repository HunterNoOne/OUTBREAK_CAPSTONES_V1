namespace Outbreak.Api.Services;

/// <summary>
/// Service contract for sending emails (OTP, notifications).
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Sends an OTP verification email to the specified recipient.
    /// </summary>
    /// <param name="toEmail">Recipient email address.</param>
    /// <param name="otp">6-digit OTP code.</param>
    /// <param name="username">Recipient username/display name.</param>
    /// <returns>True if sent successfully, false otherwise.</returns>
    Task<bool> SendOtpEmailAsync(string toEmail, string otp, string? username = null);
}

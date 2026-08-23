namespace Outbreak.Api.DTOs.Auth;

/// <summary>
/// Request to send an OTP verification code for registering a new email account.
/// </summary>
/// <param name="Email">Email address to register.</param>
/// <param name="Username">Desired username / display name.</param>
public record RegisterSendOtpRequest(string Email, string? Username);

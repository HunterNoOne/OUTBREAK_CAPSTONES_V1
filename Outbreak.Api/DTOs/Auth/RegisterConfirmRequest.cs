namespace Outbreak.Api.DTOs.Auth;

/// <summary>
/// Request to confirm registration with email, password, and OTP code.
/// </summary>
/// <param name="Email">Email address.</param>
/// <param name="Password">Account password.</param>
/// <param name="Username">Display name.</param>
/// <param name="Otp">6-digit OTP code received in email.</param>
public record RegisterConfirmRequest(string Email, string Password, string? Username, string Otp);

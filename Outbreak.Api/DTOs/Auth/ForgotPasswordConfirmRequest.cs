namespace Outbreak.Api.DTOs.Auth;

public record ForgotPasswordConfirmRequest(string Email, string Otp, string NewPassword);

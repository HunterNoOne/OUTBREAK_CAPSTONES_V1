namespace Outbreak.Api.DTOs.Auth;

public record RegisterSendOtpRequest(string Email, string? Username = null);

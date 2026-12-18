namespace Outbreak.Api.DTOs.Auth;

public record RegisterConfirmRequest(string Email, string Username, string Password, string Otp);

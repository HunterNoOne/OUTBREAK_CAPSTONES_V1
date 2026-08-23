namespace Outbreak.Api.DTOs.Auth;

/// <summary>
/// Request body for POST /api/auth/verify.
/// The client sends a Firebase ID Token obtained after signing in via Firebase Authentication.
/// </summary>
/// <param name="IdToken">Firebase ID Token (JWT) returned by Firebase Auth after sign-in.</param>
public record AuthVerifyRequest(string IdToken);

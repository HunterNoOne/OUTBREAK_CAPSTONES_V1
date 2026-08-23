namespace Outbreak.Api.DTOs.Auth;

/// <summary>
/// Response body for POST /api/auth/login.
/// </summary>
/// <param name="IdToken">Firebase ID Token (JWT) for calling protected endpoints.</param>
/// <param name="Profile">User profile information and game stats.</param>
public record LoginResponse(string IdToken, UserProfileDto Profile);

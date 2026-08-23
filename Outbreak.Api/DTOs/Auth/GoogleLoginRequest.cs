namespace Outbreak.Api.DTOs.Auth;

/// <summary>
/// Request to authenticate or register using Google Sign-In (ID Token).
/// </summary>
/// <param name="IdToken">Google ID Token or Firebase Credential Token.</param>
public record GoogleLoginRequest(string IdToken);

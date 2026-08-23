using Outbreak.Api.DTOs.Auth;

namespace Outbreak.Api.Services;

/// <summary>
/// Contract for Firebase authentication and user profile management.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Verifies a Firebase ID Token, then creates or updates the user profile
    /// in Firestore. Returns the user profile on success.
    /// </summary>
    /// <param name="idToken">Firebase ID Token (JWT) from the client.</param>
    /// <returns>User profile DTO with isNewUser flag.</returns>
    /// <exception cref="FirebaseAdmin.Auth.FirebaseAuthException">
    /// Thrown when the token is invalid or expired.
    /// </exception>
    Task<UserProfileDto> VerifyAndUpsertAsync(string idToken);
}

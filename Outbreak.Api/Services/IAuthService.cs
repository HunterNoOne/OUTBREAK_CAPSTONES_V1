using Outbreak.Api.DTOs.Auth;

namespace Outbreak.Api.Services;

/// <summary>
/// Contract for Firebase authentication, OTP registration, Google Sign-in, and user profile management.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Direct Email + Password login. Authenticates with Firebase and returns ID token + profile.
    /// </summary>
    Task<(bool Success, string Message, LoginResponse? Data)> LoginWithEmailPasswordAsync(LoginRequest request);

    /// <summary>
    /// Verifies a Firebase ID Token, then creates or updates the user profile in Firestore.
    /// </summary>
    Task<UserProfileDto> VerifyAndUpsertAsync(string idToken);

    /// <summary>
    /// Authenticates with a Google ID Token or Firebase Credential.
    /// Handles account linking if the email was previously registered via email/password.
    /// </summary>
    Task<UserProfileDto> LoginWithGoogleAsync(string idToken);

    /// <summary>
    /// Checks for duplicate email, generates a 6-digit OTP, stores it in Firestore, and emails the user.
    /// </summary>
    Task<(bool Success, string Message)> SendRegistrationOtpAsync(string email, string? username);

    /// <summary>
    /// Validates the OTP code, creates a Firebase Auth account, and creates a Firestore profile document.
    /// </summary>
    Task<(bool Success, string Message, UserProfileDto? Profile)> ConfirmRegistrationAsync(RegisterConfirmRequest request);

    /// <summary>
    /// Validates whether the given sessionId matches the active session stored in Firestore.
    /// Used for single device session enforcement.
    /// </summary>
    Task<ValidateSessionResponse> ValidateSessionAsync(ValidateSessionRequest request);
}

namespace Outbreak.Api.DTOs.Auth;

/// <summary>
/// User profile returned after successful authentication and Firestore upsert.
/// </summary>
/// <param name="Uid">Firebase UID — unique identifier for the user.</param>
/// <param name="Username">Display name (from Firebase or derived from email prefix).</param>
/// <param name="Email">User's email address.</param>
/// <param name="AvatarUrl">Profile photo URL (from Firebase provider or empty string).</param>
/// <param name="EloRating">Current ELO rating. Defaults to 1000 for new users.</param>
/// <param name="IsNewUser">True if this is the first login (account just created in Firestore).</param>
/// <param name="SessionId">Unique active session identifier to prevent concurrent logins on multiple devices.</param>
/// <param name="Role">Role của tài khoản: "Admin", "Manager", hoặc "Player".</param>
/// <param name="IsBanned">Trạng thái tài khoản (true nếu bị khóa).</param>
public record UserProfileDto(
    string Uid,
    string Username,
    string Email,
    string AvatarUrl,
    double EloRating,
    bool IsNewUser,
    string SessionId = "",
    string Role = "Player",
    bool IsBanned = false
);

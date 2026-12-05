namespace Outbreak.Api.DTOs.Auth;

/// <summary>
/// Request payload to validate an active session token.
/// </summary>
/// <param name="Uid">Firebase UID of the user.</param>
/// <param name="SessionId">Session ID currently held by the client.</param>
public record ValidateSessionRequest(string Uid, string SessionId);

/// <summary>
/// Response payload for session validation.
/// </summary>
/// <param name="IsValid">True if the session is still active and valid; false if expired, banned, or overwritten by another device.</param>
/// <param name="Message">Optional explanation message.</param>
/// <param name="Reason">Optional machine-readable reason code (e.g., "banned", "session_mismatch").</param>
public record ValidateSessionResponse(bool IsValid, string Message = "", string Reason = "");

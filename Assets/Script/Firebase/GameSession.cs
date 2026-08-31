/// <summary>
/// Static session holder — persists the authenticated user's data across scenes.
/// Set this after a successful POST /api/auth/verify call.
/// </summary>
public static class GameSession
{
    /// <summary>The currently authenticated player. Null if not signed in.</summary>
    public static UserProfileData CurrentUser { get; set; }

    /// <summary>
    /// The Firebase ID Token (JWT) for the current session.
    /// Include as Authorization: Bearer {FirebaseIdToken} when calling protected endpoints.
    /// </summary>
    public static string FirebaseIdToken { get; set; }

    /// <summary>The active session ID for single-device verification.</summary>
    public static string SessionId => CurrentUser?.sessionId;

    /// <summary>True when a user is authenticated and profile has been loaded.</summary>
    public static bool IsAuthenticated => CurrentUser != null && !string.IsNullOrEmpty(FirebaseIdToken);

    /// <summary>Clear session data on logout.</summary>
    public static void Clear()
    {
        CurrentUser    = null;
        FirebaseIdToken = null;
    }
}

using System;

public static class GameSession
{
    private static string _firebaseIdToken;

    public static UserProfileData CurrentUser { get; set; }
    public static DateTime TokenUpdatedAtUtc { get; private set; } = DateTime.MinValue;

    public static string FirebaseIdToken
    {
        get => _firebaseIdToken;
        set
        {
            _firebaseIdToken = value;
            TokenUpdatedAtUtc = string.IsNullOrEmpty(value) ? DateTime.MinValue : DateTime.UtcNow;
        }
    }

    public static string SessionId => CurrentUser?.sessionId;
    public static bool IsAuthenticated => CurrentUser != null && !string.IsNullOrEmpty(_firebaseIdToken);

    public static void Clear()
    {
        CurrentUser = null;
        _firebaseIdToken = null;
        TokenUpdatedAtUtc = DateTime.MinValue;
    }
}

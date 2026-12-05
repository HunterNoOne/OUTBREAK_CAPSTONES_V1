public static class GameSession
{
    public static UserProfileData CurrentUser { get; set; }
    public static string FirebaseIdToken { get; set; }
    public static string SessionId => CurrentUser?.sessionId;
    public static bool IsAuthenticated => CurrentUser != null && !string.IsNullOrEmpty(FirebaseIdToken);

    public static void Clear()
    {
        CurrentUser = null;
        FirebaseIdToken = null;
    }
}

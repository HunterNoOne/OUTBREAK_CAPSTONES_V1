using System;

/// <summary>
/// Plain C# model matching the UserProfileDto returned by POST /api/auth/verify.
/// Serializable for JsonUtility parsing.
/// </summary>
[Serializable]
public class UserProfileData
{
    public string uid;
    public string username;
    public string email;
    public string avatarUrl;
    public double eloRating;
    public bool   isNewUser;
    public string sessionId;
}

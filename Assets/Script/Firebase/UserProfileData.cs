using System;
using System.Collections.Generic;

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
    public bool   isNewUser;
    public string sessionId;
    public string role;
    public bool isBanned;
    public int coins = 1000;
    public List<int> unlockedMaps = new List<int> { 0 };
}

[Serializable]
public class PurchaseMapRequestData
{
    public int mapId;
}

[Serializable]
public class PurchaseMapResponseData
{
    public bool success;
    public string message;
    public int coins;
    public List<int> unlockedMaps;
    public string error;
}

/// <summary>
/// Response payload returned by POST /api/auth/login.
/// </summary>
[Serializable]
public class LoginResponseData
{
    public string idToken;
    public UserProfileData profile;
}

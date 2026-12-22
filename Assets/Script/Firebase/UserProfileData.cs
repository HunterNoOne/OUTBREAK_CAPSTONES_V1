using System;
using System.Collections.Generic;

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
    public List<string> unlockedCharacters = new List<string> { "kane" };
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

[Serializable]
public class LoginResponseData
{
    public string idToken;
    public UserProfileData profile;
    public UserProfileData user;

    public UserProfileData ResolvedProfile =>
        profile != null && !string.IsNullOrEmpty(profile.uid) ? profile : user;
}

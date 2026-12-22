namespace Outbreak.Api.DTOs.Auth;


public record UserProfileDto(
    string Uid,
    string Username,
    string Email,
    string AvatarUrl,
    bool IsNewUser,
    string SessionId = "",
    string Role = "Player",
    bool IsBanned = false,
    int Coins = 1000,
    List<int>? UnlockedMaps = null,
    List<string>? UnlockedCharacters = null
);

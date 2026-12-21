namespace Outbreak.Api.DTOs.Shop;

public record ShopMapItemDto(int MapId, string Name, int Price, bool IsActive = true, string ThumbnailUrl = "");

public record PurchaseMapRequest(int MapId);

public record PurchaseMapResponse(bool Success, string Message, int Coins, List<int> UnlockedMaps);

public record ShopTransactionDto(
    string TransactionId,
    string Uid,
    string Username,
    int MapId,
    string MapName,
    int Price,
    int CoinsBefore,
    int CoinsAfter,
    DateTime PurchasedAt);

public record ShopTransactionsSummaryDto(
    int TotalTransactions,
    int TotalRevenueCoins,
    List<ShopTransactionDto> Items);

public record CreateShopMapRequest(int MapId, string Name, int Price, bool IsActive = true, string ThumbnailUrl = "");

public record UpdateShopMapRequest(string Name, int Price, bool IsActive, string ThumbnailUrl = "");

public record ShopCharacterItemDto(
    string CharacterId,
    string Name,
    int Price,
    bool IsActive = true,
    string PrefabKey = "Player_V2",
    string ThumbnailUrl = "",
    string Description = "");

public record PurchaseCharacterRequest(string CharacterId);

public record PurchaseCharacterResponse(bool Success, string Message, int Coins, List<string> UnlockedCharacters);

public record CreateShopCharacterRequest(
    string CharacterId,
    string Name,
    int Price,
    bool IsActive = true,
    string PrefabKey = "Player_V2",
    string ThumbnailUrl = "",
    string Description = "");

public record UpdateShopCharacterRequest(
    string Name,
    int Price,
    bool IsActive,
    string PrefabKey = "Player_V2",
    string ThumbnailUrl = "",
    string Description = "");

public record AccountTransactionDto(
    string Id,
    string Type,
    string Title,
    int CoinsDelta,
    int AmountVnd,
    string Status,
    DateTime CreatedAt);

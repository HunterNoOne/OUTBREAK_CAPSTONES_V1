namespace Outbreak.Api.DTOs.Shop;

public record ShopMapItemDto(int MapId, string Name, int Price, bool IsActive = true);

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

public record CreateShopMapRequest(int MapId, string Name, int Price, bool IsActive = true);

public record UpdateShopMapRequest(string Name, int Price, bool IsActive);

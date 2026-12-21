using Outbreak.Api.DTOs.Shop;

namespace Outbreak.Api.Services;

public interface IShopService
{
    Task<List<ShopMapItemDto>> GetActiveMapsAsync(CancellationToken ct = default);
    Task<List<ShopMapItemDto>> GetAllMapsAsync(CancellationToken ct = default);
    Task<ShopMapItemDto?> GetMapByIdAsync(int mapId, CancellationToken ct = default);
    Task<(bool Created, string? Error, ShopMapItemDto? Item)> CreateMapAsync(CreateShopMapRequest request, CancellationToken ct = default);
    Task<ShopMapItemDto> UpdateMapAsync(int mapId, UpdateShopMapRequest request, CancellationToken ct = default);
    Task DeleteMapAsync(int mapId, CancellationToken ct = default);
    Task<PurchaseMapResponse> PurchaseMapAsync(string uid, int mapId, CancellationToken ct = default);
    Task<List<ShopCharacterItemDto>> GetActiveCharactersAsync(CancellationToken ct = default);
    Task<List<ShopCharacterItemDto>> GetAllCharactersAsync(CancellationToken ct = default);
    Task<(bool Created, string? Error, ShopCharacterItemDto? Item)> CreateCharacterAsync(CreateShopCharacterRequest request, CancellationToken ct = default);
    Task<ShopCharacterItemDto> UpdateCharacterAsync(string characterId, UpdateShopCharacterRequest request, CancellationToken ct = default);
    Task DeleteCharacterAsync(string characterId, CancellationToken ct = default);
    Task<PurchaseCharacterResponse> PurchaseCharacterAsync(string uid, string characterId, CancellationToken ct = default);
    Task<List<ShopTransactionDto>> GetUserHistoryAsync(string uid, int limit = 30, CancellationToken ct = default);
    Task<List<AccountTransactionDto>> GetUserAccountHistoryAsync(string uid, int limit = 50, CancellationToken ct = default);
    Task<ShopTransactionsSummaryDto> GetAdminTransactionsAsync(int limit = 50, CancellationToken ct = default);
}

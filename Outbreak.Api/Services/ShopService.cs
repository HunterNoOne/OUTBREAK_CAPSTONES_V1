using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Shop;

namespace Outbreak.Api.Services;

public sealed class ShopService : IShopService
{
    private static readonly Dictionary<int, ShopMapItemDto> DefaultCatalog = new()
    {
        [0] = new ShopMapItemDto(0, "Map 1: Medical Facility", 0, true),
        [1] = new ShopMapItemDto(1, "Map 2: The Forest", 1000, true),
        [2] = new ShopMapItemDto(2, "Map 3: Research Institute", 1500, true),
    };

    private readonly FirestoreDb _db;
    private readonly ILogger<ShopService> _logger;

    public ShopService(FirestoreDb db, ILogger<ShopService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<ShopMapItemDto>> GetActiveMapsAsync(CancellationToken ct = default)
    {
        var all = await GetAllMapsAsync(ct);
        return all.Where(m => m.IsActive).ToList();
    }

    public async Task<List<ShopMapItemDto>> GetAllMapsAsync(CancellationToken ct = default)
    {
        var snap = await _db.Collection("shop_items").GetSnapshotAsync(ct);
        if (snap.Count == 0)
            return DefaultCatalog.Values.OrderBy(m => m.MapId).ToList();

        return snap.Documents
            .Select(MapShopItem)
            .Where(m => m != null)
            .Cast<ShopMapItemDto>()
            .OrderBy(m => m.MapId)
            .ToList();
    }

    public async Task<ShopMapItemDto?> GetMapByIdAsync(int mapId, CancellationToken ct = default)
    {
        var snap = await _db.Collection("shop_items").Document(mapId.ToString()).GetSnapshotAsync(ct);
        if (snap.Exists)
            return MapShopItem(snap);

        return DefaultCatalog.TryGetValue(mapId, out var fallback) ? fallback : null;
    }

    public async Task<(bool Created, string? Error, ShopMapItemDto? Item)> CreateMapAsync(
        CreateShopMapRequest request,
        CancellationToken ct = default)
    {
        var docRef = _db.Collection("shop_items").Document(request.MapId.ToString());
        var existing = await docRef.GetSnapshotAsync(ct);
        if (existing.Exists)
            return (false, $"Map ID {request.MapId} already exists.", null);

        var trimmedName = request.Name.Trim();
        await docRef.SetAsync(new Dictionary<string, object>
        {
            ["mapId"] = request.MapId,
            ["name"] = trimmedName,
            ["price"] = request.Price,
            ["isActive"] = request.IsActive,
            ["updatedAt"] = Timestamp.GetCurrentTimestamp()
        }, cancellationToken: ct);

        return (true, null, new ShopMapItemDto(request.MapId, trimmedName, request.Price, request.IsActive));
    }

    public async Task<ShopMapItemDto> UpdateMapAsync(
        int mapId,
        UpdateShopMapRequest request,
        CancellationToken ct = default)
    {
        var trimmedName = request.Name.Trim();
        await _db.Collection("shop_items").Document(mapId.ToString()).SetAsync(new Dictionary<string, object>
        {
            ["mapId"] = mapId,
            ["name"] = trimmedName,
            ["price"] = request.Price,
            ["isActive"] = request.IsActive,
            ["updatedAt"] = Timestamp.GetCurrentTimestamp()
        }, SetOptions.MergeAll, ct);

        return new ShopMapItemDto(mapId, trimmedName, request.Price, request.IsActive);
    }

    public async Task DeleteMapAsync(int mapId, CancellationToken ct = default)
    {
        await _db.Collection("shop_items").Document(mapId.ToString()).DeleteAsync(cancellationToken: ct);
    }

    public async Task<PurchaseMapResponse> PurchaseMapAsync(
        string uid,
        int mapId,
        CancellationToken ct = default)
    {
        var mapItem = await GetMapByIdAsync(mapId, ct);
        if (mapItem == null || !mapItem.IsActive)
            return new PurchaseMapResponse(false, $"Map ID {mapId} is not available in shop.", 0, new List<int>());

        if (mapItem.Price <= 0)
            return new PurchaseMapResponse(false, $"Map ID {mapId} is already free.", 0, new List<int>());

        DocumentReference userRef = _db.Collection("users").Document(uid);
        DocumentReference txRef = _db.Collection("shop_transactions").Document();

        var result = await _db.RunTransactionAsync(async transaction =>
        {
            DocumentSnapshot snap = await transaction.GetSnapshotAsync(userRef, ct);
            if (!snap.Exists)
                throw new InvalidOperationException("User profile not found.");

            int currentCoins = ReadInt(snap, "coins", 1000);
            string username = snap.TryGetValue<string>("username", out var uname) && !string.IsNullOrWhiteSpace(uname)
                ? uname
                : uid;

            List<int> unlockedMaps = new() { 0 };
            if (snap.ContainsField("unlockedMaps"))
            {
                var rawMaps = snap.GetValue<IEnumerable<object>>("unlockedMaps");
                if (rawMaps != null)
                    unlockedMaps = rawMaps.Select(Convert.ToInt32).ToList();
            }

            if (unlockedMaps.Contains(mapId))
                return new PurchaseMapResponse(false, "Map already owned.", currentCoins, unlockedMaps);

            if (currentCoins < mapItem.Price)
                return new PurchaseMapResponse(false, $"Insufficient coins. Need {mapItem.Price}, have {currentCoins}.", currentCoins, unlockedMaps);

            int newCoins = currentCoins - mapItem.Price;
            unlockedMaps.Add(mapId);
            var now = Timestamp.GetCurrentTimestamp();

            transaction.Update(userRef, new Dictionary<string, object>
            {
                ["coins"] = newCoins,
                ["unlockedMaps"] = unlockedMaps,
                ["lastUpdated"] = now
            });

            transaction.Set(txRef, new Dictionary<string, object>
            {
                ["transactionId"] = txRef.Id,
                ["uid"] = uid,
                ["username"] = username,
                ["mapId"] = mapItem.MapId,
                ["mapName"] = mapItem.Name,
                ["price"] = mapItem.Price,
                ["coinsBefore"] = currentCoins,
                ["coinsAfter"] = newCoins,
                ["purchasedAt"] = now
            });

            return new PurchaseMapResponse(true, "Purchase successful.", newCoins, unlockedMaps);
        }, cancellationToken: ct);

        if (result.Success)
        {
            _logger.LogInformation("[Shop] User {Uid} purchased Map {MapId} for {Price} coins. Remaining: {Coins}",
                uid, mapId, mapItem.Price, result.Coins);
        }

        return result;
    }

    public async Task<List<ShopTransactionDto>> GetUserHistoryAsync(
        string uid,
        int limit = 30,
        CancellationToken ct = default)
    {
        int clampedLimit = Math.Clamp(limit, 1, 100);
        var snap = await _db.Collection("shop_transactions")
            .WhereEqualTo("uid", uid)
            .GetSnapshotAsync(ct);

        return snap.Documents
            .Select(MapTransaction)
            .OrderByDescending(t => t.PurchasedAt)
            .Take(clampedLimit)
            .ToList();
    }

    public async Task<ShopTransactionsSummaryDto> GetAdminTransactionsAsync(
        int limit = 50,
        CancellationToken ct = default)
    {
        int clampedLimit = Math.Clamp(limit, 1, 200);
        var snap = await _db.Collection("shop_transactions").GetSnapshotAsync(ct);

        var list = snap.Documents
            .Select(MapTransaction)
            .OrderByDescending(t => t.PurchasedAt)
            .Take(clampedLimit)
            .ToList();

        int totalRevenue = snap.Documents.Sum(d => ReadInt(d, "price", 0));
        return new ShopTransactionsSummaryDto(snap.Count, totalRevenue, list);
    }

    private static ShopMapItemDto? MapShopItem(DocumentSnapshot doc)
    {
        if (!doc.Exists) return null;
        int mapId = doc.ContainsField("mapId")
            ? ReadInt(doc, "mapId", -1)
            : int.TryParse(doc.Id, out var parsed) ? parsed : -1;
        if (mapId < 0) return null;

        string name = doc.TryGetValue<string>("name", out var n) ? n : $"Map {mapId + 1}";
        int price = ReadInt(doc, "price", 0);
        bool isActive = !doc.ContainsField("isActive") || doc.GetValue<bool>("isActive");
        return new ShopMapItemDto(mapId, name, price, isActive);
    }

    private static ShopTransactionDto MapTransaction(DocumentSnapshot doc)
    {
        string txId = doc.TryGetValue<string>("transactionId", out var id) ? id : doc.Id;
        string uid = doc.TryGetValue<string>("uid", out var u) ? u : string.Empty;
        string username = doc.TryGetValue<string>("username", out var un) ? un : uid;
        int mapId = ReadInt(doc, "mapId", 0);
        string mapName = doc.TryGetValue<string>("mapName", out var mn) ? mn : $"Map {mapId + 1}";
        int price = ReadInt(doc, "price", 0);
        int coinsBefore = ReadInt(doc, "coinsBefore", 0);
        int coinsAfter = ReadInt(doc, "coinsAfter", 0);
        DateTime purchasedAt = doc.TryGetValue<Timestamp>("purchasedAt", out var ts) ? ts.ToDateTime() : DateTime.MinValue;

        return new ShopTransactionDto(txId, uid, username, mapId, mapName, price, coinsBefore, coinsAfter, purchasedAt);
    }

    private static int ReadInt(DocumentSnapshot doc, string field, int fallback)
    {
        return doc.ContainsField(field) ? Convert.ToInt32(doc.GetValue<object>(field)) : fallback;
    }
}

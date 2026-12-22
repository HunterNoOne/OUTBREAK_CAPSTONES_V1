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
    private static List<ShopMapItemDto>? _cachedMaps;
    private static List<ShopCharacterItemDto>? _cachedCharacters;
    private static readonly object _cacheLock = new();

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
        lock (_cacheLock)
        {
            if (_cachedMaps != null) return new List<ShopMapItemDto>(_cachedMaps);
        }

        var snap = await _db.Collection("shop_items").GetSnapshotAsync(ct);
        var list = snap.Count == 0
            ? DefaultCatalog.Values.OrderBy(m => m.MapId).ToList()
            : snap.Documents
                .Select(MapShopItem)
                .Where(m => m != null)
                .Cast<ShopMapItemDto>()
                .OrderBy(m => m.MapId)
                .ToList();

        lock (_cacheLock) { _cachedMaps = list; }
        return new List<ShopMapItemDto>(list);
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
        var thumbUrl = (request.ThumbnailUrl ?? string.Empty).Trim();
        await docRef.SetAsync(new Dictionary<string, object>
        {
            ["mapId"] = request.MapId,
            ["name"] = trimmedName,
            ["price"] = request.Price,
            ["isActive"] = request.IsActive,
            ["thumbnailUrl"] = thumbUrl,
            ["updatedAt"] = Timestamp.GetCurrentTimestamp()
        }, cancellationToken: ct);

        lock (_cacheLock) { _cachedMaps = null; }
        return (true, null, new ShopMapItemDto(request.MapId, trimmedName, request.Price, request.IsActive, thumbUrl));
    }

    public async Task<ShopMapItemDto> UpdateMapAsync(
        int mapId,
        UpdateShopMapRequest request,
        CancellationToken ct = default)
    {
        var trimmedName = request.Name.Trim();
        var thumbUrl = (request.ThumbnailUrl ?? string.Empty).Trim();
        await _db.Collection("shop_items").Document(mapId.ToString()).SetAsync(new Dictionary<string, object>
        {
            ["mapId"] = mapId,
            ["name"] = trimmedName,
            ["price"] = request.Price,
            ["isActive"] = request.IsActive,
            ["thumbnailUrl"] = thumbUrl,
            ["updatedAt"] = Timestamp.GetCurrentTimestamp()
        }, SetOptions.MergeAll, ct);

        lock (_cacheLock) { _cachedMaps = null; }
        return new ShopMapItemDto(mapId, trimmedName, request.Price, request.IsActive, thumbUrl);
    }

    public async Task DeleteMapAsync(int mapId, CancellationToken ct = default)
    {
        await _db.Collection("shop_items").Document(mapId.ToString()).DeleteAsync(cancellationToken: ct);
        lock (_cacheLock) { _cachedMaps = null; }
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

        DocumentReference userRef = await ResolveUserDocRefAsync(uid, ct);
        DocumentReference txRef = _db.Collection("shop_transactions").Document();

        var result = await _db.RunTransactionAsync(async transaction =>
        {
            DocumentSnapshot snap = await transaction.GetSnapshotAsync(userRef, ct);
            if (!snap.Exists)
                return new PurchaseMapResponse(false, "User profile not found. Please log in again.", 0, new List<int>());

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

    public async Task<List<ShopCharacterItemDto>> GetActiveCharactersAsync(CancellationToken ct = default)
    {
        var all = await GetAllCharactersAsync(ct);
        return all.Where(c => c.IsActive).ToList();
    }

    public async Task<List<ShopCharacterItemDto>> GetAllCharactersAsync(CancellationToken ct = default)
    {
        lock (_cacheLock)
        {
            if (_cachedCharacters != null) return new List<ShopCharacterItemDto>(_cachedCharacters);
        }

        var snap = await _db.Collection("shop_characters").GetSnapshotAsync(ct);
        var list = snap.Count == 0
            ? new List<ShopCharacterItemDto>()
            : snap.Documents
                .Select(MapShopCharacterItem)
                .Where(c => c != null)
                .Cast<ShopCharacterItemDto>()
                .OrderBy(c => c.Price)
                .ToList();

        lock (_cacheLock) { _cachedCharacters = list; }
        return new List<ShopCharacterItemDto>(list);
    }

    public async Task<(bool Created, string? Error, ShopCharacterItemDto? Item)> CreateCharacterAsync(
        CreateShopCharacterRequest request,
        CancellationToken ct = default)
    {
        string normalizedId = (request.CharacterId ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalizedId))
            return (false, "Character ID is required.", null);

        var docRef = _db.Collection("shop_characters").Document(normalizedId);
        var existing = await docRef.GetSnapshotAsync(ct);
        if (existing.Exists)
            return (false, $"Character ID '{normalizedId}' already exists.", null);

        string trimmedName = request.Name.Trim();
        string prefabKey = string.IsNullOrWhiteSpace(request.PrefabKey) ? "Player_V2" : request.PrefabKey.Trim();
        string thumbUrl = (request.ThumbnailUrl ?? string.Empty).Trim();
        string desc = (request.Description ?? string.Empty).Trim();

        await docRef.SetAsync(new Dictionary<string, object>
        {
            ["characterId"] = normalizedId,
            ["name"] = trimmedName,
            ["price"] = request.Price,
            ["isActive"] = request.IsActive,
            ["prefabKey"] = prefabKey,
            ["thumbnailUrl"] = thumbUrl,
            ["description"] = desc,
            ["updatedAt"] = Timestamp.GetCurrentTimestamp()
        }, cancellationToken: ct);

        lock (_cacheLock) { _cachedCharacters = null; }
        return (true, null, new ShopCharacterItemDto(normalizedId, trimmedName, request.Price, request.IsActive, prefabKey, thumbUrl, desc));
    }

    public async Task<ShopCharacterItemDto> UpdateCharacterAsync(
        string characterId,
        UpdateShopCharacterRequest request,
        CancellationToken ct = default)
    {
        string normalizedId = (characterId ?? string.Empty).Trim().ToLowerInvariant();
        string trimmedName = request.Name.Trim();
        string prefabKey = string.IsNullOrWhiteSpace(request.PrefabKey) ? "Player_V2" : request.PrefabKey.Trim();
        string thumbUrl = (request.ThumbnailUrl ?? string.Empty).Trim();
        string desc = (request.Description ?? string.Empty).Trim();

        await _db.Collection("shop_characters").Document(normalizedId).SetAsync(new Dictionary<string, object>
        {
            ["characterId"] = normalizedId,
            ["name"] = trimmedName,
            ["price"] = request.Price,
            ["isActive"] = request.IsActive,
            ["prefabKey"] = prefabKey,
            ["thumbnailUrl"] = thumbUrl,
            ["description"] = desc,
            ["updatedAt"] = Timestamp.GetCurrentTimestamp()
        }, SetOptions.MergeAll, ct);

        lock (_cacheLock) { _cachedCharacters = null; }
        return new ShopCharacterItemDto(normalizedId, trimmedName, request.Price, request.IsActive, prefabKey, thumbUrl, desc);
    }

    public async Task DeleteCharacterAsync(string characterId, CancellationToken ct = default)
    {
        string normalizedId = (characterId ?? string.Empty).Trim().ToLowerInvariant();
        await _db.Collection("shop_characters").Document(normalizedId).DeleteAsync(cancellationToken: ct);
        lock (_cacheLock) { _cachedCharacters = null; }
    }

    public async Task<PurchaseCharacterResponse> PurchaseCharacterAsync(
        string uid,
        string characterId,
        CancellationToken ct = default)
    {
        string normalizedId = (characterId ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalizedId))
            return new PurchaseCharacterResponse(false, "Character ID is required.", 0, new List<string>());

        var charItem = await GetCharacterByIdAsync(normalizedId, ct);
        if (charItem == null || !charItem.IsActive)
            return new PurchaseCharacterResponse(false, $"Character '{normalizedId}' is not available in shop.", 0, new List<string>());

        if (charItem.Price <= 0)
            return new PurchaseCharacterResponse(false, $"Character '{charItem.Name}' is already free.", 0, new List<string> { normalizedId });

        DocumentReference userRef = await ResolveUserDocRefAsync(uid, ct);
        DocumentReference txRef = _db.Collection("shop_transactions").Document();

        var result = await _db.RunTransactionAsync(async transaction =>
        {
            DocumentSnapshot snap = await transaction.GetSnapshotAsync(userRef, ct);
            int currentCoins = snap.Exists ? ReadInt(snap, "coins", 1000) : 1000;
            string username = snap.Exists && snap.TryGetValue<string>("username", out var uname) && !string.IsNullOrWhiteSpace(uname)
                ? uname
                : uid;

            var unlockedChars = new List<string> { "kane" };
            if (snap.Exists && snap.TryGetValue<List<object>>("unlockedCharacters", out var existing) && existing != null)
            {
                foreach (var obj in existing)
                {
                    string id = obj?.ToString()?.Trim().ToLowerInvariant() ?? string.Empty;
                    if (!string.IsNullOrEmpty(id) && !unlockedChars.Contains(id))
                        unlockedChars.Add(id);
                }
            }

            if (unlockedChars.Contains(normalizedId))
                return new PurchaseCharacterResponse(false, $"Character '{charItem.Name}' is already owned.", currentCoins, unlockedChars);

            if (currentCoins < charItem.Price)
                return new PurchaseCharacterResponse(false, $"Insufficient coins. Need {charItem.Price}, have {currentCoins}.", currentCoins, unlockedChars);

            int newCoins = currentCoins - charItem.Price;
            unlockedChars.Add(normalizedId);

            var userUpdate = new Dictionary<string, object>
            {
                ["username"] = username,
                ["coins"] = newCoins,
                ["unlockedCharacters"] = unlockedChars,
                ["updatedAt"] = Timestamp.GetCurrentTimestamp()
            };
            if (!snap.Exists)
                userUpdate["uid"] = uid;

            transaction.Set(userRef, userUpdate, SetOptions.MergeAll);

            transaction.Set(txRef, new Dictionary<string, object>
            {
                ["transactionId"] = txRef.Id,
                ["uid"] = uid,
                ["username"] = username,
                ["itemType"] = "character",
                ["characterId"] = normalizedId,
                ["mapId"] = -1,
                ["mapName"] = $"Character: {charItem.Name}",
                ["price"] = charItem.Price,
                ["coinsBefore"] = currentCoins,
                ["coinsAfter"] = newCoins,
                ["purchasedAt"] = Timestamp.GetCurrentTimestamp()
            });

            return new PurchaseCharacterResponse(true, "Purchase successful.", newCoins, unlockedChars);
        }, cancellationToken: ct);

        if (result.Success)
        {
            _logger.LogInformation("[Shop] User {Uid} purchased Character {CharacterId} for {Price} coins. Remaining: {Coins}",
                uid, normalizedId, charItem.Price, result.Coins);
        }

        return result;
    }

    private async Task<DocumentReference> ResolveUserDocRefAsync(string uid, CancellationToken ct)
    {
        var directRef = _db.Collection("users").Document(uid);
        var directSnap = await directRef.GetSnapshotAsync(ct);
        if (directSnap.Exists) return directRef;

        var linkedSnap = await _db.Collection("users")
            .WhereEqualTo("linkedGoogleUid", uid)
            .Limit(1)
            .GetSnapshotAsync(ct);

        if (linkedSnap.Count > 0)
        {
            return linkedSnap.Documents[0].Reference;
        }

        return directRef;
    }

    private async Task<ShopCharacterItemDto?> GetCharacterByIdAsync(string characterId, CancellationToken ct)
    {
        var snap = await _db.Collection("shop_characters").Document(characterId).GetSnapshotAsync(ct);
        return snap.Exists ? MapShopCharacterItem(snap) : null;
    }

    private static ShopCharacterItemDto? MapShopCharacterItem(DocumentSnapshot doc)
    {
        if (!doc.Exists) return null;
        string id = doc.TryGetValue<string>("characterId", out var cid) && !string.IsNullOrWhiteSpace(cid)
            ? cid.Trim().ToLowerInvariant()
            : doc.Id.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(id)) return null;

        string name = doc.TryGetValue<string>("name", out var n) && !string.IsNullOrWhiteSpace(n) ? n : id.ToUpperInvariant();
        int price = ReadInt(doc, "price", 0);
        bool isActive = !doc.ContainsField("isActive") || doc.GetValue<bool>("isActive");
        string prefabKey = doc.TryGetValue<string>("prefabKey", out var pk) && !string.IsNullOrWhiteSpace(pk) ? pk : "Player_V2";
        string thumbUrl = doc.TryGetValue<string>("thumbnailUrl", out var tu) ? tu ?? string.Empty : string.Empty;
        string desc = doc.TryGetValue<string>("description", out var d) ? d ?? string.Empty : string.Empty;
        return new ShopCharacterItemDto(id, name, price, isActive, prefabKey, thumbUrl, desc);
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

    public async Task<List<AccountTransactionDto>> GetUserAccountHistoryAsync(
        string uid,
        int limit = 50,
        CancellationToken ct = default)
    {
        int clampedLimit = Math.Clamp(limit, 1, 100);
        var userRef = await ResolveUserDocRefAsync(uid, ct);
        var uidCandidates = new HashSet<string>(StringComparer.Ordinal) { uid, userRef.Id };

        var results = new List<AccountTransactionDto>();

        foreach (string targetUid in uidCandidates)
        {
            var shopSnap = await _db.Collection("shop_transactions")
                .WhereEqualTo("uid", targetUid)
                .GetSnapshotAsync(ct);

            foreach (var doc in shopSnap.Documents)
            {
                var tx = MapTransaction(doc);
                results.Add(new AccountTransactionDto(
                    tx.TransactionId,
                    "purchase",
                    tx.MapName,
                    -Math.Abs(tx.Price),
                    0,
                    "COMPLETED",
                    tx.PurchasedAt));
            }

            var paySnap = await _db.Collection("payment_orders")
                .WhereEqualTo("uid", targetUid)
                .GetSnapshotAsync(ct);

            foreach (var doc in paySnap.Documents)
            {
                string orderId = doc.TryGetValue<object>("orderCode", out var oc) ? oc?.ToString() ?? doc.Id : doc.Id;
                string pkgId = doc.TryGetValue<string>("packageId", out var pid) ? pid : string.Empty;
                string pkgName = doc.TryGetValue<string>("packageName", out var pn) && !string.IsNullOrWhiteSpace(pn)
                    ? pn
                    : pkgId switch
                    {
                        "coins_1000" => "Top-Up: Starter Pack",
                        "coins_2500" => "Top-Up: Tactical Pack",
                        "coins_7000" => "Top-Up: Commander Pack",
                        _ => "Top-Up Coins"
                    };
                int coins = ReadInt(doc, "coins", 0);
                int amountVnd = ReadInt(doc, "amountVnd", ReadInt(doc, "amount", 0));
                string status = doc.TryGetValue<string>("status", out var st) && !string.IsNullOrWhiteSpace(st)
                    ? st.ToUpperInvariant()
                    : "PENDING";
                DateTime createdAt = doc.TryGetValue<Timestamp>("createdAt", out var ts) ? ts.ToDateTime() : DateTime.MinValue;

                results.Add(new AccountTransactionDto(
                    orderId,
                    "topup",
                    pkgName,
                    Math.Abs(coins),
                    amountVnd,
                    status,
                    createdAt));
            }
        }

        return results
            .GroupBy(r => $"{r.Type}:{r.Id}")
            .Select(g => g.First())
            .OrderByDescending(r => r.CreatedAt)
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
        string thumbUrl = doc.TryGetValue<string>("thumbnailUrl", out var tu) ? tu ?? string.Empty : string.Empty;
        return new ShopMapItemDto(mapId, name, price, isActive, thumbUrl);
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

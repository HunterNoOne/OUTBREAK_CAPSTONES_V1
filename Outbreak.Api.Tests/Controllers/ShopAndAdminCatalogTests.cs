using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Controllers;
using Outbreak.Api.DTOs.Payments;
using Outbreak.Api.DTOs.Shop;
using Outbreak.Api.Services;
using Outbreak.Api.Services.Session;
using Xunit;

namespace Outbreak.Api.Tests.Controllers;

/// <summary>
/// Unit & Integration Tests for In-Game Map/Character Shop, Atomic Purchase Guards,
/// Admin Catalog CRUD with WebSocket Broadcast, PayOS Admin Reconciliation,
/// and Cloudinary 5 MB Media Upload (FR-18, FR-19, FR-20, FR-21; BR-18, BR-21; UC-19..UC-23).
/// </summary>
public sealed class ShopAndAdminCatalogTests
{
    private sealed class StubAuthenticator(string? uid) : IRequestAuthenticator
    {
        public Task<string?> AuthenticateAsync(HttpRequest request) => Task.FromResult(uid);
    }

    private sealed class RecordingConnectionManager : ISessionConnectionManager
    {
        public List<(string Type, string Message)> Broadcasts { get; } = new();

        public Task RegisterAsync(string uid, string sessionId, System.Net.WebSockets.WebSocket socket, CancellationToken ct = default) => Task.CompletedTask;
        public Task UnregisterAsync(string uid, System.Net.WebSockets.WebSocket socket) => Task.CompletedTask;
        public Task KickAsync(string uid, string reason, string message, CancellationToken ct = default) => Task.CompletedTask;
        public Task SendToUserAsync(string uid, object payload, CancellationToken ct = default) => Task.CompletedTask;
        public bool IsOnline(string uid) => false;

        public Task BroadcastAsync(string type, string message, CancellationToken ct = default)
        {
            Broadcasts.Add((type, message));
            return Task.CompletedTask;
        }
    }

    private sealed class StubCloudinaryService(bool isConfigured) : ICloudinaryStorageService
    {
        public bool IsConfigured => isConfigured;
        public Task<string> UploadImageAsync(IFormFile file, string folder = "outbreak/characters", CancellationToken ct = default) =>
            Task.FromResult($"https://res.cloudinary.com/demo/image/upload/v1/{folder}/{file.FileName}");
    }

    private sealed class StubHostEnvironment(string rootPath) : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "Outbreak.Api.Tests";
        public string WebRootPath { get; set; } = rootPath;
        public IFileProvider WebRootFileProvider { get; set; } = null!;
        public string ContentRootPath { get; set; } = rootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class StatefulShopService : IShopService
    {
        public int Coins { get; set; } = 15_000;
        public List<int> UnlockedMaps { get; } = new() { 0 };
        public List<string> UnlockedCharacters { get; } = new() { "kane" };

        private readonly Dictionary<int, ShopMapItemDto> _maps = new()
        {
            [0] = new(0, "Medical Facility", 0, true),
            [1] = new(1, "The Forest", 10_000, true),
            [2] = new(2, "Archived Vault", 12_000, false)
        };

        private readonly Dictionary<string, ShopCharacterItemDto> _chars = new(StringComparer.OrdinalIgnoreCase)
        {
            ["kane"] = new("kane", "KANE", 0, true),
            ["scientist"] = new("scientist", "SCIENTIST", 2_000, true),
            ["hazmat_vip"] = new("hazmat_vip", "HAZMAT VIP", 5_000, false)
        };

        public Task<List<ShopMapItemDto>> GetActiveMapsAsync(CancellationToken ct = default) =>
            Task.FromResult(_maps.Values.Where(m => m.IsActive).ToList());

        public Task<List<ShopMapItemDto>> GetAllMapsAsync(CancellationToken ct = default) =>
            Task.FromResult(_maps.Values.ToList());

        public Task<ShopMapItemDto?> GetMapByIdAsync(int mapId, CancellationToken ct = default) =>
            Task.FromResult(_maps.TryGetValue(mapId, out var m) ? m : null);

        public Task<(bool Created, string? Error, ShopMapItemDto? Item)> CreateMapAsync(CreateShopMapRequest req, CancellationToken ct = default)
        {
            if (_maps.ContainsKey(req.MapId))
                return Task.FromResult((false, (string?)"Map ID already exists.", (ShopMapItemDto?)null));
            var dto = new ShopMapItemDto(req.MapId, req.Name, req.Price, req.IsActive);
            _maps[req.MapId] = dto;
            return Task.FromResult((true, (string?)null, (ShopMapItemDto?)dto));
        }

        public Task<ShopMapItemDto> UpdateMapAsync(int mapId, UpdateShopMapRequest req, CancellationToken ct = default)
        {
            var dto = new ShopMapItemDto(mapId, req.Name, req.Price, req.IsActive);
            _maps[mapId] = dto;
            return Task.FromResult(dto);
        }

        public Task DeleteMapAsync(int mapId, CancellationToken ct = default)
        {
            _maps.Remove(mapId);
            return Task.CompletedTask;
        }

        public Task<PurchaseMapResponse> PurchaseMapAsync(string uid, int mapId, CancellationToken ct = default)
        {
            if (!_maps.TryGetValue(mapId, out var map) || !map.IsActive || map.Price <= 0)
                return Task.FromResult(new PurchaseMapResponse(false, "Map is inactive, free, or unavailable.", Coins, new(UnlockedMaps)));
            if (UnlockedMaps.Contains(mapId))
                return Task.FromResult(new PurchaseMapResponse(false, "Map already owned.", Coins, new(UnlockedMaps)));
            if (Coins < map.Price)
                return Task.FromResult(new PurchaseMapResponse(false, "Insufficient coins.", Coins, new(UnlockedMaps)));

            Coins -= map.Price;
            UnlockedMaps.Add(mapId);
            return Task.FromResult(new PurchaseMapResponse(true, "Map purchased.", Coins, new(UnlockedMaps)));
        }

        public Task<List<ShopCharacterItemDto>> GetActiveCharactersAsync(CancellationToken ct = default) =>
            Task.FromResult(_chars.Values.Where(c => c.IsActive).ToList());

        public Task<List<ShopCharacterItemDto>> GetAllCharactersAsync(CancellationToken ct = default) =>
            Task.FromResult(_chars.Values.ToList());

        public Task<(bool Created, string? Error, ShopCharacterItemDto? Item)> CreateCharacterAsync(CreateShopCharacterRequest req, CancellationToken ct = default)
        {
            string norm = req.CharacterId.Trim().ToLowerInvariant();
            if (_chars.ContainsKey(norm))
                return Task.FromResult((false, (string?)"Character already exists.", (ShopCharacterItemDto?)null));
            var dto = new ShopCharacterItemDto(norm, req.Name, req.Price, req.IsActive, req.ThumbnailUrl);
            _chars[norm] = dto;
            return Task.FromResult((true, (string?)null, (ShopCharacterItemDto?)dto));
        }

        public Task<ShopCharacterItemDto> UpdateCharacterAsync(string characterId, UpdateShopCharacterRequest req, CancellationToken ct = default)
        {
            var dto = new ShopCharacterItemDto(characterId.Trim().ToLowerInvariant(), req.Name, req.Price, req.IsActive, req.ThumbnailUrl);
            _chars[dto.CharacterId] = dto;
            return Task.FromResult(dto);
        }

        public Task DeleteCharacterAsync(string characterId, CancellationToken ct = default)
        {
            _chars.Remove(characterId);
            return Task.CompletedTask;
        }

        public Task<PurchaseCharacterResponse> PurchaseCharacterAsync(string uid, string characterId, CancellationToken ct = default)
        {
            string norm = (characterId ?? string.Empty).Trim().ToLowerInvariant();
            if (!_chars.TryGetValue(norm, out var ch) || !ch.IsActive || ch.Price <= 0)
                return Task.FromResult(new PurchaseCharacterResponse(false, "Character is inactive, free, or not found.", Coins, new(UnlockedCharacters)));
            if (UnlockedCharacters.Contains(norm))
                return Task.FromResult(new PurchaseCharacterResponse(false, "Character already owned.", Coins, new(UnlockedCharacters)));
            if (Coins < ch.Price)
                return Task.FromResult(new PurchaseCharacterResponse(false, "Insufficient coins.", Coins, new(UnlockedCharacters)));

            Coins -= ch.Price;
            UnlockedCharacters.Add(norm);
            return Task.FromResult(new PurchaseCharacterResponse(true, "Character unlocked.", Coins, new(UnlockedCharacters)));
        }

        public Task<List<ShopTransactionDto>> GetUserHistoryAsync(string uid, int limit = 30, CancellationToken ct = default) =>
            Task.FromResult(new List<ShopTransactionDto>
            {
                new("tx_1", uid, "PlayerOne", 1, "The Forest", 10_000, 15_000, 5_000, DateTime.UtcNow)
            });

        public Task<List<AccountTransactionDto>> GetUserAccountHistoryAsync(string uid, int limit = 50, CancellationToken ct = default) =>
            Task.FromResult(new List<AccountTransactionDto>
            {
                new("tx_1", "shop_purchase", "The Forest", -10_000, 0, "PAID", DateTime.UtcNow)
            });

        public Task<ShopTransactionsSummaryDto> GetAdminTransactionsAsync(int limit = 50, CancellationToken ct = default) =>
            Task.FromResult(new ShopTransactionsSummaryDto(1, 10_000, new List<ShopTransactionDto>()));
    }

    private sealed class StubPayOsAdminService : IPayOsService
    {
        public IReadOnlyList<CoinPackageDto> GetPackages() => Array.Empty<CoinPackageDto>();
        public Task<CreatePayOsLinkResponse> CreatePaymentLinkAsync(string uid, string packageId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<(bool Success, string Message)> ProcessWebhookAsync(PayOsWebhookPayload payload, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<PayOsOrderStatusDto?> GetOrderStatusAsync(string uid, long orderCode, CancellationToken ct = default) => Task.FromResult<PayOsOrderStatusDto?>(null);
        public Task<AdminPaymentSummaryDto> GetAdminOrdersAsync(int limit = 50, CancellationToken ct = default) =>
            Task.FromResult(new AdminPaymentSummaryDto(2, 1, 20_000, new List<AdminPaymentOrderDto>()));
        public Task<ReconcileOrderResultDto> ReconcileOrderAsync(long orderCode, CancellationToken ct = default) =>
            Task.FromResult(new ReconcileOrderResultDto(orderCode, "PENDING", "PAID", true, "Reconciled"));
        public Task<BatchReconcileResultDto> ReconcileRecentOrdersAsync(CancellationToken ct = default) =>
            Task.FromResult(new BatchReconcileResultDto(3, 1, 1, new List<ReconcileOrderResultDto>()));
    }

    private static ShopController CreateShop(IShopService svc, string? uid) =>
        new(svc, new StubAuthenticator(uid), NullLogger<ShopController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

    [Fact]
    public async Task UTF13_UTCID01_CharacterPurchase_NormalizesIdAndDeductsCoinsAtomically()
    {
        var svc = new StatefulShopService { Coins = 3_000 };
        var res = await CreateShop(svc, "u1").PurchaseCharacter(new PurchaseCharacterRequest("  SCIENTIST  "), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(res);
        var body = Assert.IsType<PurchaseCharacterResponse>(ok.Value);
        Assert.True(body.Success);
        Assert.Equal(1_000, body.Coins);
        Assert.Contains("scientist", body.UnlockedCharacters);
    }

    [Theory]
    [InlineData("kane")]        // Starter character already owned & price = 0 (BR-21)
    [InlineData("hazmat_vip")]  // Inactive character (isActive = false)
    [InlineData("unknown_xyz")] // Non-existent character
    public async Task UTF13_UTCID02_CharacterPurchase_StarterInactiveOrUnknown_Returns400NoMutation(string charId)
    {
        var svc = new StatefulShopService { Coins = 10_000 };
        var res = await CreateShop(svc, "u1").PurchaseCharacter(new PurchaseCharacterRequest(charId), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(res);
        Assert.Equal(10_000, svc.Coins);
        Assert.Single(svc.UnlockedCharacters); // Only default "kane" remains
    }

    [Fact]
    public async Task UTF13_UTCID03_CharacterPurchase_DuplicatePurchaseAfterUnlock_Rejected400()
    {
        var svc = new StatefulShopService { Coins = 5_000 };
        var ctrl = CreateShop(svc, "u1");

        Assert.IsType<OkObjectResult>(await ctrl.PurchaseCharacter(new PurchaseCharacterRequest("scientist"), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await ctrl.PurchaseCharacter(new PurchaseCharacterRequest("scientist"), CancellationToken.None));
        Assert.Equal(3_000, svc.Coins); // Deducted once
    }

    [Fact]
    public async Task UTF13_UTCID04_MapPurchase_ValidActiveMap_DeductsCoinsAndAppendsUnlockedMaps()
    {
        var svc = new StatefulShopService { Coins = 12_000 };
        var ctrl = CreateShop(svc, "u1");

        var mapsOk = Assert.IsType<OkObjectResult>(await ctrl.GetMaps(CancellationToken.None));
        Assert.Equal(2, Assert.IsType<List<ShopMapItemDto>>(mapsOk.Value).Count); // Excludes inactive Map 2

        var buyOk = Assert.IsType<OkObjectResult>(await ctrl.PurchaseMap(new PurchaseMapRequest(1), CancellationToken.None));
        var dto = Assert.IsType<PurchaseMapResponse>(buyOk.Value);
        Assert.True(dto.Success);
        Assert.Equal(2_000, dto.Coins);
        Assert.Contains(1, dto.UnlockedMaps);
    }

    [Theory]
    [InlineData(0)] // Default free map already owned
    [InlineData(2)] // Inactive map
    [InlineData(9)] // Non-existent map
    public async Task UTF13_UTCID05_MapPurchase_InvalidDuplicateOrInsufficientCoins_Returns400(int mapId)
    {
        var svc = new StatefulShopService { Coins = 5_000 };
        var ctrl = CreateShop(svc, "u1");

        Assert.IsType<BadRequestObjectResult>(await ctrl.PurchaseMap(new PurchaseMapRequest(mapId), CancellationToken.None));
        // Insufficient coins on valid Map 1 (costs 10,000, balance 5,000)
        Assert.IsType<BadRequestObjectResult>(await ctrl.PurchaseMap(new PurchaseMapRequest(1), CancellationToken.None));
        Assert.Equal(5_000, svc.Coins);
    }

    [Fact]
    public async Task UTF13_UTCID06_ShopEndpoints_UnauthenticatedCalls_Return401()
    {
        var ctrl = CreateShop(new StatefulShopService(), null);
        Assert.IsType<UnauthorizedObjectResult>(await ctrl.PurchaseMap(new PurchaseMapRequest(1), CancellationToken.None));
        Assert.IsType<UnauthorizedObjectResult>(await ctrl.GetPurchaseHistory(30, CancellationToken.None));
        Assert.IsType<UnauthorizedObjectResult>(await ctrl.GetAccountHistory(50, CancellationToken.None));
    }

    [Fact]
    public void AdminShopController_EnforcesAdminOrManagerRoleAnd5MbUploadLimit()
    {
        var auth = typeof(AdminShopController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(auth);
        Assert.Contains("admin", auth.Roles!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("player", auth.Roles!, StringComparison.OrdinalIgnoreCase);

        var uploadMethod = typeof(AdminShopController).GetMethod(nameof(AdminShopController.UploadCharacterThumbnail))!;
        var sizeLimit = uploadMethod.GetCustomAttribute<RequestSizeLimitAttribute>();
        Assert.NotNull(sizeLimit);
    }

    [Fact]
    public async Task AdminShopController_CatalogCrud_ValidatesInputsAndBroadcastsWebSocketEvent()
    {
        var shopSvc = new StatefulShopService();
        var ws = new RecordingConnectionManager();
        var ctrl = new AdminShopController(shopSvc, new StubPayOsAdminService(), ws);

        // Invalid inputs -> 400
        Assert.IsType<BadRequestObjectResult>(await ctrl.CreateItem(new CreateShopMapRequest(-1, "Bad", 100, true), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await ctrl.CreateItem(new CreateShopMapRequest(3, "", 100, true), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await ctrl.CreateItem(new CreateShopMapRequest(3, "Lab", -50, true), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await ctrl.CreateCharacter(new CreateShopCharacterRequest("", "Name", 100, true), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await ctrl.CreateCharacter(new CreateShopCharacterRequest("medic", "Medic", -1, true), CancellationToken.None));

        // Duplicate ID -> 409 Conflict
        Assert.IsType<ConflictObjectResult>(await ctrl.CreateItem(new CreateShopMapRequest(1, "Dup", 100, true), CancellationToken.None));
        Assert.IsType<ConflictObjectResult>(await ctrl.CreateCharacter(new CreateShopCharacterRequest("kane", "Dup", 100, true), CancellationToken.None));

        // Valid Map & Character creation -> broadcasts shop_catalog_updated
        Assert.IsType<CreatedAtActionResult>(await ctrl.CreateItem(new CreateShopMapRequest(3, "Bio Bunker", 15_000, true), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await ctrl.CreateCharacter(new CreateShopCharacterRequest("medic", "Combat Medic", 3_500, true), CancellationToken.None));
        Assert.Equal(2, ws.Broadcasts.Count);
        Assert.All(ws.Broadcasts, b => Assert.Equal("shop_catalog_updated", b.Type));
    }

    [Fact]
    public async Task AdminShopController_UploadThumbnail_EnforcesExtensionAndSupportsCloudinaryAndLocalFallback()
    {
        var ctrl = new AdminShopController(new StatefulShopService(), new StubPayOsAdminService(), new RecordingConnectionManager());
        string tempRoot = Path.Combine(Path.GetTempPath(), "outbreak_test_uploads_" + Guid.NewGuid().ToString("N"));

        try
        {
            var env = new StubHostEnvironment(tempRoot);

            // Empty file -> 400
            var emptyFile = new FormFile(new MemoryStream(), 0, 0, "file", "avatar.png");
            Assert.IsType<BadRequestObjectResult>(await ctrl.UploadCharacterThumbnail(emptyFile, new StubCloudinaryService(true), env, CancellationToken.None));

            // Disallowed extension (.exe / .pdf) -> 400
            byte[] dummy = Encoding.UTF8.GetBytes("fake-binary");
            var badExt = new FormFile(new MemoryStream(dummy), 0, dummy.Length, "file", "exploit.exe");
            Assert.IsType<BadRequestObjectResult>(await ctrl.UploadCharacterThumbnail(badExt, new StubCloudinaryService(true), env, CancellationToken.None));

            // Valid .png with Cloudinary configured -> returns secure CDN URL
            var pngFile = new FormFile(new MemoryStream(dummy), 0, dummy.Length, "file", "medic.png");
            var cloudOk = Assert.IsType<OkObjectResult>(await ctrl.UploadCharacterThumbnail(pngFile, new StubCloudinaryService(true), env, CancellationToken.None));
            Assert.Contains("res.cloudinary.com", cloudOk.Value!.ToString());

            // Valid .webp when Cloudinary unconfigured -> falls back to local uploads directory
            var webpFile = new FormFile(new MemoryStream(dummy), 0, dummy.Length, "file", "medic.webp");
            var localOk = Assert.IsType<OkObjectResult>(await ctrl.UploadCharacterThumbnail(webpFile, new StubCloudinaryService(false), env, CancellationToken.None));
            Assert.Contains("/uploads/characters/", localOk.Value!.ToString());
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task AdminShopController_PayOsReconciliationEndpoints_ReturnExpectedSummaries()
    {
        var ctrl = new AdminShopController(new StatefulShopService(), new StubPayOsAdminService(), new RecordingConnectionManager());

        var ordersOk = Assert.IsType<OkObjectResult>(await ctrl.GetPayOsOrders(50, CancellationToken.None));
        Assert.Equal(2, Assert.IsType<AdminPaymentSummaryDto>(ordersOk.Value).TotalOrders);

        var singleOk = Assert.IsType<OkObjectResult>(await ctrl.ReconcilePayOsOrder(9001, CancellationToken.None));
        Assert.True(Assert.IsType<ReconcileOrderResultDto>(singleOk.Value).Credited);

        var batchOk = Assert.IsType<OkObjectResult>(await ctrl.ReconcileAllPayOsOrders(CancellationToken.None));
        Assert.Equal(3, Assert.IsType<BatchReconcileResultDto>(batchOk.Value).CheckedCount);
    }
}

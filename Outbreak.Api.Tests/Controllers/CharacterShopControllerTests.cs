using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Controllers;
using Outbreak.Api.DTOs.Shop;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests.Controllers;

public sealed class CharacterShopControllerTests
{
    [Fact]
    public async Task GetCharacters_ReturnsActiveCharactersIncludingScientistAt2000Coins()
    {
        var controller = CreateController(new FakeShopService(), "user-1");

        var result = await controller.GetCharacters(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var items = Assert.IsType<List<ShopCharacterItemDto>>(ok.Value);
        Assert.Equal(2, items.Count);
        Assert.Contains(items, c => c.CharacterId == "kane" && c.Price == 0);
        Assert.Contains(items, c => c.CharacterId == "scientist" && c.Price == 2000);
    }

    [Fact]
    public async Task PurchaseCharacter_ReturnsUnauthorized_WhenTokenInvalid()
    {
        var controller = CreateController(new FakeShopService(), authenticatedUid: null);

        var result = await controller.PurchaseCharacter(new PurchaseCharacterRequest("scientist"), CancellationToken.None);

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task PurchaseCharacter_ReturnsOkAndDeducts2000Coins_WhenSufficientCoins()
    {
        var service = new FakeShopService(initialCoins: 2500);
        var controller = CreateController(service, "user-1");

        var result = await controller.PurchaseCharacter(new PurchaseCharacterRequest("scientist"), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<PurchaseCharacterResponse>(ok.Value);
        Assert.True(response.Success);
        Assert.Equal(500, response.Coins);
        Assert.Contains("scientist", response.UnlockedCharacters);
    }

    [Fact]
    public async Task PurchaseCharacter_ReturnsBadRequest_WhenInsufficientCoins()
    {
        var service = new FakeShopService(initialCoins: 1000);
        var controller = CreateController(service, "user-1");

        var result = await controller.PurchaseCharacter(new PurchaseCharacterRequest("scientist"), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    private static ShopController CreateController(IShopService shopService, string? authenticatedUid)
    {
        var controller = new ShopController(
            shopService,
            new FakeRequestAuthenticator(authenticatedUid),
            NullLogger<ShopController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return controller;
    }

    private sealed class FakeRequestAuthenticator : IRequestAuthenticator
    {
        private readonly string? _uid;

        public FakeRequestAuthenticator(string? uid) => _uid = uid;

        public Task<string?> AuthenticateAsync(HttpRequest request) => Task.FromResult(_uid);
    }

    private sealed class FakeShopService : IShopService
    {
        private int _coins;
        private readonly List<string> _unlockedCharacters = new() { "kane" };

        public FakeShopService(int initialCoins = 2000) => _coins = initialCoins;

        public Task<List<ShopCharacterItemDto>> GetActiveCharactersAsync(CancellationToken ct = default)
        {
            return Task.FromResult(new List<ShopCharacterItemDto>
            {
                new("kane", "KANE", 0, true),
                new("scientist", "SCIENTIST", 2000, true)
            });
        }

        public Task<List<ShopCharacterItemDto>> GetAllCharactersAsync(CancellationToken ct = default) => GetActiveCharactersAsync(ct);
        public Task<(bool Created, string? Error, ShopCharacterItemDto? Item)> CreateCharacterAsync(CreateShopCharacterRequest request, CancellationToken ct = default) => Task.FromResult((true, (string?)null, (ShopCharacterItemDto?)new ShopCharacterItemDto(request.CharacterId, request.Name, request.Price, request.IsActive)));
        public Task<ShopCharacterItemDto> UpdateCharacterAsync(string characterId, UpdateShopCharacterRequest request, CancellationToken ct = default) => Task.FromResult(new ShopCharacterItemDto(characterId, request.Name, request.Price, request.IsActive));
        public Task DeleteCharacterAsync(string characterId, CancellationToken ct = default) => Task.CompletedTask;

        public Task<PurchaseCharacterResponse> PurchaseCharacterAsync(string uid, string characterId, CancellationToken ct = default)
        {
            string normalized = characterId.Trim().ToLowerInvariant();
            if (_unlockedCharacters.Contains(normalized))
                return Task.FromResult(new PurchaseCharacterResponse(false, "Already owned.", _coins, new List<string>(_unlockedCharacters)));

            const int price = 2000;
            if (_coins < price)
                return Task.FromResult(new PurchaseCharacterResponse(false, "Insufficient coins.", _coins, new List<string>(_unlockedCharacters)));

            _coins -= price;
            _unlockedCharacters.Add(normalized);
            return Task.FromResult(new PurchaseCharacterResponse(true, "Purchase successful.", _coins, new List<string>(_unlockedCharacters)));
        }

        public Task<List<ShopMapItemDto>> GetActiveMapsAsync(CancellationToken ct = default) => Task.FromResult(new List<ShopMapItemDto>());
        public Task<List<ShopMapItemDto>> GetAllMapsAsync(CancellationToken ct = default) => Task.FromResult(new List<ShopMapItemDto>());
        public Task<ShopMapItemDto?> GetMapByIdAsync(int mapId, CancellationToken ct = default) => Task.FromResult<ShopMapItemDto?>(null);
        public Task<(bool Created, string? Error, ShopMapItemDto? Item)> CreateMapAsync(CreateShopMapRequest request, CancellationToken ct = default) => Task.FromResult((false, (string?)"Not used", (ShopMapItemDto?)null));
        public Task<ShopMapItemDto> UpdateMapAsync(int mapId, UpdateShopMapRequest request, CancellationToken ct = default) => throw new NotImplementedException();
        public Task DeleteMapAsync(int mapId, CancellationToken ct = default) => Task.CompletedTask;
        public Task<PurchaseMapResponse> PurchaseMapAsync(string uid, int mapId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<List<ShopTransactionDto>> GetUserHistoryAsync(string uid, int limit = 30, CancellationToken ct = default) => Task.FromResult(new List<ShopTransactionDto>());
        public Task<List<AccountTransactionDto>> GetUserAccountHistoryAsync(string uid, int limit = 50, CancellationToken ct = default) => Task.FromResult(new List<AccountTransactionDto>());
        public Task<ShopTransactionsSummaryDto> GetAdminTransactionsAsync(int limit = 50, CancellationToken ct = default) => Task.FromResult(new ShopTransactionsSummaryDto(0, 0, new List<ShopTransactionDto>()));
    }
}

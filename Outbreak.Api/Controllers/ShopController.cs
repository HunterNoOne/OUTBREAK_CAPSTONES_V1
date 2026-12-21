using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.DTOs.Shop;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

[ApiController]
[Route("api/shop")]
[Produces("application/json")]
public class ShopController : ControllerBase
{
    private readonly IShopService _shopService;
    private readonly IRequestAuthenticator _authenticator;
    private readonly ILogger<ShopController> _logger;

    public ShopController(
        IShopService shopService,
        IRequestAuthenticator authenticator,
        ILogger<ShopController> logger)
    {
        _shopService = shopService;
        _authenticator = authenticator;
        _logger = logger;
    }

    [HttpGet("maps")]
    public async Task<IActionResult> GetMaps(CancellationToken ct)
    {
        var items = await _shopService.GetActiveMapsAsync(ct);
        return Ok(items);
    }

    [HttpGet("characters")]
    public async Task<IActionResult> GetCharacters(CancellationToken ct)
    {
        var items = await _shopService.GetActiveCharactersAsync(ct);
        return Ok(items);
    }

    [HttpPost("purchase-character")]
    public async Task<IActionResult> PurchaseCharacter([FromBody] PurchaseCharacterRequest request, CancellationToken ct)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrEmpty(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        try
        {
            var result = await _shopService.PurchaseCharacterAsync(uid, request.CharacterId, ct);
            if (!result.Success)
                return BadRequest(new { error = result.Message, coins = result.Coins, unlockedCharacters = result.UnlockedCharacters });

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Shop] Error purchasing character {CharacterId} for user {Uid}", request.CharacterId, uid);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = $"Failed to process purchase: {ex.Message}" });
        }
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetPurchaseHistory(
        [FromQuery] string? uid = null,
        [FromQuery] int limit = 30,
        CancellationToken ct = default)
    {
        string? resolvedUid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrWhiteSpace(resolvedUid)) resolvedUid = uid;
        if (string.IsNullOrWhiteSpace(resolvedUid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        var history = await _shopService.GetUserHistoryAsync(resolvedUid, limit, ct);
        return Ok(history);
    }

    [HttpGet("account-history")]
    public async Task<IActionResult> GetAccountHistory(
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrWhiteSpace(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        var history = await _shopService.GetUserAccountHistoryAsync(uid, limit, ct);
        return Ok(history);
    }

    [HttpPost("purchase-map")]
    public async Task<IActionResult> PurchaseMap([FromBody] PurchaseMapRequest request, CancellationToken ct)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrEmpty(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        try
        {
            var result = await _shopService.PurchaseMapAsync(uid, request.MapId, ct);
            if (!result.Success)
                return BadRequest(new { error = result.Message, coins = result.Coins, unlockedMaps = result.UnlockedMaps });

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Shop] Error purchasing map {MapId} for user {Uid}", request.MapId, uid);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = $"Failed to process purchase: {ex.Message}" });
        }
    }
}

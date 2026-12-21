using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.DTOs.Shop;
using Outbreak.Api.Services;
using Outbreak.Api.Services.Session;

namespace Outbreak.Api.Controllers;

[ApiController]
[Route("api/admin/shop")]
[Produces("application/json")]
[Authorize(Roles = "admin,Admin,manager,Manager")]
public class AdminShopController : ControllerBase
{
    private readonly IShopService _shopService;
    private readonly IPayOsService _payOsService;
    private readonly ISessionConnectionManager _connections;

    public AdminShopController(IShopService shopService, IPayOsService payOsService, ISessionConnectionManager connections)
    {
        _shopService = shopService;
        _payOsService = payOsService;
        _connections = connections;
    }

    [HttpGet("items")]
    public async Task<IActionResult> GetItems(CancellationToken ct)
    {
        return Ok(await _shopService.GetAllMapsAsync(ct));
    }

    [HttpGet("items/{mapId:int}")]
    public async Task<IActionResult> GetItem(int mapId, CancellationToken ct)
    {
        var item = await _shopService.GetMapByIdAsync(mapId, ct);
        if (item == null)
            return NotFound(new { error = $"Map ID {mapId} not found." });

        return Ok(item);
    }

    [HttpPost("items")]
    public async Task<IActionResult> CreateItem([FromBody] CreateShopMapRequest request, CancellationToken ct)
    {
        if (request.MapId < 0) return BadRequest(new { error = "Invalid mapId." });
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { error = "Map name is required." });
        if (request.Price < 0) return BadRequest(new { error = "Price cannot be negative." });

        var (created, error, item) = await _shopService.CreateMapAsync(request, ct);
        if (!created)
            return Conflict(new { error });

        await _connections.BroadcastAsync("shop_catalog_updated", "Map added.", ct);
        return CreatedAtAction(nameof(GetItem), new { mapId = item!.MapId }, item);
    }

    [HttpPut("items/{mapId:int}")]
    public async Task<IActionResult> UpdateItem(int mapId, [FromBody] UpdateShopMapRequest request, CancellationToken ct)
    {
        if (mapId < 0) return BadRequest(new { error = "Invalid mapId." });
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { error = "Map name is required." });
        if (request.Price < 0) return BadRequest(new { error = "Price cannot be negative." });

        var updated = await _shopService.UpdateMapAsync(mapId, request, ct);
        await _connections.BroadcastAsync("shop_catalog_updated", "Map updated.", ct);
        return Ok(updated);
    }

    [HttpDelete("items/{mapId:int}")]
    public async Task<IActionResult> DeleteItem(int mapId, CancellationToken ct)
    {
        await _shopService.DeleteMapAsync(mapId, ct);
        await _connections.BroadcastAsync("shop_catalog_updated", "Map deleted.", ct);
        return Ok(new { message = $"Map ID {mapId} deleted." });
    }

    [HttpGet("characters")]
    public async Task<IActionResult> GetCharacters(CancellationToken ct)
    {
        return Ok(await _shopService.GetAllCharactersAsync(ct));
    }

    [HttpPost("characters")]
    public async Task<IActionResult> CreateCharacter([FromBody] CreateShopCharacterRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.CharacterId)) return BadRequest(new { error = "Character ID is required." });
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { error = "Character name is required." });
        if (request.Price < 0) return BadRequest(new { error = "Price cannot be negative." });

        var (created, error, item) = await _shopService.CreateCharacterAsync(request, ct);
        if (!created)
            return Conflict(new { error });

        await _connections.BroadcastAsync("shop_catalog_updated", "Character added.", ct);
        return Ok(item);
    }

    [HttpPut("characters/{characterId}")]
    public async Task<IActionResult> UpdateCharacter(string characterId, [FromBody] UpdateShopCharacterRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(characterId)) return BadRequest(new { error = "Invalid characterId." });
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { error = "Character name is required." });
        if (request.Price < 0) return BadRequest(new { error = "Price cannot be negative." });

        var updated = await _shopService.UpdateCharacterAsync(characterId, request, ct);
        await _connections.BroadcastAsync("shop_catalog_updated", "Character updated.", ct);
        return Ok(updated);
    }

    [HttpDelete("characters/{characterId}")]
    public async Task<IActionResult> DeleteCharacter(string characterId, CancellationToken ct)
    {
        await _shopService.DeleteCharacterAsync(characterId, ct);
        await _connections.BroadcastAsync("shop_catalog_updated", "Character deleted.", ct);
        return Ok(new { message = $"Character '{characterId}' deleted." });
    }

    [HttpPost("characters/upload-thumbnail")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadCharacterThumbnail(
        IFormFile file,
        [FromServices] ICloudinaryStorageService cloudinary,
        [FromServices] IWebHostEnvironment env,
        CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No file uploaded." });

        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp"))
            return BadRequest(new { error = "Only .png, .jpg, .jpeg, .webp files are allowed." });

        if (cloudinary.IsConfigured)
        {
            string secureUrl = await cloudinary.UploadImageAsync(file, "outbreak/characters", ct);
            return Ok(new { url = secureUrl, storage = "cloudinary" });
        }

        string webRoot = string.IsNullOrWhiteSpace(env.WebRootPath)
            ? Path.Combine(env.ContentRootPath, "wwwroot")
            : env.WebRootPath;
        string uploadDir = Path.Combine(webRoot, "uploads", "characters");
        Directory.CreateDirectory(uploadDir);

        string fileName = $"{Guid.NewGuid():N}{ext}";
        string fullPath = Path.Combine(uploadDir, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, ct);
        }

        return Ok(new { url = $"/uploads/characters/{fileName}", storage = "local" });
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions([FromQuery] int limit = 50, CancellationToken ct = default)
    {
        return Ok(await _shopService.GetAdminTransactionsAsync(limit, ct));
    }

    [HttpGet("payments")]
    public async Task<IActionResult> GetPayOsOrders([FromQuery] int limit = 50, CancellationToken ct = default)
    {
        return Ok(await _payOsService.GetAdminOrdersAsync(limit, ct));
    }

    [HttpPost("payments/{orderCode:long}/reconcile")]
    public async Task<IActionResult> ReconcilePayOsOrder(long orderCode, CancellationToken ct = default)
    {
        return Ok(await _payOsService.ReconcileOrderAsync(orderCode, ct));
    }

    [HttpPost("payments/reconcile-all")]
    public async Task<IActionResult> ReconcileAllPayOsOrders(CancellationToken ct = default)
    {
        return Ok(await _payOsService.ReconcileRecentOrdersAsync(ct));
    }
}

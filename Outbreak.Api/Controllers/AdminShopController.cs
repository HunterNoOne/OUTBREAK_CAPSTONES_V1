using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.DTOs.Shop;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

[ApiController]
[Route("api/admin/shop")]
[Produces("application/json")]
[Authorize(Roles = "admin,Admin,manager,Manager")]
public class AdminShopController : ControllerBase
{
    private readonly IShopService _shopService;
    private readonly IPayOsService _payOsService;

    public AdminShopController(IShopService shopService, IPayOsService payOsService)
    {
        _shopService = shopService;
        _payOsService = payOsService;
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

        return CreatedAtAction(nameof(GetItem), new { mapId = item!.MapId }, item);
    }

    [HttpPut("items/{mapId:int}")]
    public async Task<IActionResult> UpdateItem(int mapId, [FromBody] UpdateShopMapRequest request, CancellationToken ct)
    {
        if (mapId < 0) return BadRequest(new { error = "Invalid mapId." });
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { error = "Map name is required." });
        if (request.Price < 0) return BadRequest(new { error = "Price cannot be negative." });

        var updated = await _shopService.UpdateMapAsync(mapId, request, ct);
        return Ok(updated);
    }

    [HttpDelete("items/{mapId:int}")]
    public async Task<IActionResult> DeleteItem(int mapId, CancellationToken ct)
    {
        await _shopService.DeleteMapAsync(mapId, ct);
        return Ok(new { message = $"Map ID {mapId} deleted." });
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
}

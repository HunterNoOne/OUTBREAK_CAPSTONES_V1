using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc;

namespace Outbreak.Api.Controllers;

/// <summary>
/// Handles in-game Shop operations: listing purchasable maps and atomic map purchases.
/// </summary>
[ApiController]
[Route("api/shop")]
[Produces("application/json")]
public class ShopController : ControllerBase
{
    private readonly FirestoreDb _firestoreDb;
    private readonly ILogger<ShopController> _logger;

    private static readonly Dictionary<int, ShopMapItem> MapCatalog = new()
    {
        [0] = new ShopMapItem(0, "Map 1: Cơ Sở Thí Nghiệm & Sơ Tán", 0),
        [1] = new ShopMapItem(1, "Map 2: Rừng Rậm", 1000),
        [2] = new ShopMapItem(2, "Map 3: Viện Nghiên Cứu", 1500),
    };

    public ShopController(FirestoreDb firestoreDb, ILogger<ShopController> logger)
    {
        _firestoreDb = firestoreDb;
        _logger = logger;
    }

    [HttpGet("maps")]
    public IActionResult GetMaps()
    {
        return Ok(MapCatalog.Values.ToList());
    }

    [HttpPost("purchase-map")]
    public async Task<IActionResult> PurchaseMap([FromBody] PurchaseMapRequest request)
    {
        string? authHeader = Request.Headers.Authorization.FirstOrDefault();
        string? uidHeader = Request.Headers["X-User-Uid"].FirstOrDefault();
        string? sessionHeader = Request.Headers["X-Session-Id"].FirstOrDefault();

        string? uid = null;

        if (!string.IsNullOrEmpty(uidHeader) && !string.IsNullOrEmpty(sessionHeader))
        {
            DocumentSnapshot authSnap = await _firestoreDb.Collection("users").Document(uidHeader).GetSnapshotAsync();
            if (authSnap.Exists && authSnap.TryGetValue<string>("activeSessionId", out var activeSid) && activeSid == sessionHeader)
            {
                uid = uidHeader;
            }
        }

        if (string.IsNullOrEmpty(uid) && !string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            string idToken = authHeader["Bearer ".Length..].Trim();
            try
            {
                FirebaseToken decoded = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);
                uid = decoded.Uid;
            }
            catch (Exception ex)
            {
                _logger.LogDebug("Firebase token verify failed: {Message}", ex.Message);
            }
        }

        if (string.IsNullOrEmpty(uid))
        {
            return Unauthorized(new { error = "Invalid or expired session/token." });
        }

        if (!MapCatalog.TryGetValue(request.MapId, out var mapItem))
        {
            return BadRequest(new { error = $"Map ID {request.MapId} does not exist in shop." });
        }

        if (mapItem.Price <= 0)
        {
            return BadRequest(new { error = $"Map ID {request.MapId} is already free." });
        }

        DocumentReference userRef = _firestoreDb.Collection("users").Document(uid);

        try
        {
            var result = await _firestoreDb.RunTransactionAsync(async transaction =>
            {
                DocumentSnapshot snap = await transaction.GetSnapshotAsync(userRef);
                if (!snap.Exists)
                {
                    throw new InvalidOperationException("User profile not found.");
                }

                int currentCoins = snap.ContainsField("coins")
                    ? Convert.ToInt32(snap.GetValue<object>("coins"))
                    : 1000;

                List<int> unlockedMaps = new() { 0 };
                if (snap.ContainsField("unlockedMaps"))
                {
                    var rawMaps = snap.GetValue<IEnumerable<object>>("unlockedMaps");
                    if (rawMaps != null)
                    {
                        unlockedMaps = rawMaps.Select(Convert.ToInt32).ToList();
                    }
                }

                if (unlockedMaps.Contains(request.MapId))
                {
                    return new PurchaseTransactionResult(false, "Map already owned.", currentCoins, unlockedMaps);
                }

                if (currentCoins < mapItem.Price)
                {
                    return new PurchaseTransactionResult(false, $"Insufficient coins. Need {mapItem.Price}, have {currentCoins}.", currentCoins, unlockedMaps);
                }

                int newCoins = currentCoins - mapItem.Price;
                unlockedMaps.Add(request.MapId);

                transaction.Update(userRef, new Dictionary<string, object>
                {
                    ["coins"] = newCoins,
                    ["unlockedMaps"] = unlockedMaps,
                    ["lastUpdated"] = Timestamp.GetCurrentTimestamp()
                });

                return new PurchaseTransactionResult(true, "Purchase successful.", newCoins, unlockedMaps);
            });

            if (!result.Success)
            {
                return BadRequest(new { error = result.Message, coins = result.Coins, unlockedMaps = result.UnlockedMaps });
            }

            _logger.LogInformation("[Shop] User {Uid} purchased Map {MapId} for {Price} coins. Remaining: {Coins}", uid, request.MapId, mapItem.Price, result.Coins);
            return Ok(new PurchaseMapResponse(true, result.Message, result.Coins, result.UnlockedMaps));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Shop] Error purchasing map {MapId} for user {Uid}", request.MapId, uid);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = $"Failed to process purchase: {ex.Message}" });
        }
    }

    private record PurchaseTransactionResult(bool Success, string Message, int Coins, List<int> UnlockedMaps);
}

public record ShopMapItem(int MapId, string Name, int Price);
public record PurchaseMapRequest(int MapId);
public record PurchaseMapResponse(bool Success, string Message, int Coins, List<int> UnlockedMaps);

using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.DTOs.Educational;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

/// <summary>
/// REST API dành riêng cho Web Admin Dashboard:
/// - Thống kê Dashboard (Overview stats)
/// - Quản lý Người dùng & Phân quyền Role (Admin, Manager, Player)
/// - Cấu hình Hệ thống & Bật/Tắt AI Gemini
/// - Quản lý Kho câu hỏi Quiz
/// - Quản lý Item Spawn Rates & Match History
/// Base route: /api/admin
/// </summary>
[ApiController]
[Route("api/admin")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly FirestoreDb _db;
    private readonly IAiQuizService _ai;
    private readonly ILogger<AdminController> _logger;

    public AdminController(FirestoreDb db, IAiQuizService ai, ILogger<AdminController> logger)
    {
        _db     = db;
        _ai     = ai;
        _logger = logger;
    }

    // ══════════════════════════════════════════════════════════════════════
    // 1. DASHBOARD OVERVIEW STATS
    // ══════════════════════════════════════════════════════════════════════

    [HttpGet("stats")]
    public async Task<IActionResult> GetDashboardStats()
    {
        var usersSnap     = await _db.Collection("users").GetSnapshotAsync();
        var matchesSnap   = await _db.Collection("match_history").GetSnapshotAsync();
        var questionsSnap = await _db.Collection("educational_content").WhereEqualTo("type", "quiz").GetSnapshotAsync();
        var aiConfigSnap  = await _db.Collection("system_config").Document("ai_settings").GetSnapshotAsync();

        bool aiEnabled = true;
        int  aiChance  = 10;
        if (aiConfigSnap.Exists)
        {
            if (aiConfigSnap.TryGetValue<bool>("aiEnabled", out var ae)) aiEnabled = ae;
            if (aiConfigSnap.TryGetValue<int>("aiChancePercent", out var ac)) aiChance = ac;
        }

        // Thống kê tỉ lệ thắng các phe
        int survivorWins = 0, infectedWins = 0, dcaWins = 0;
        foreach (var doc in matchesSnap.Documents)
        {
            if (doc.TryGetValue<string>("winningFaction", out var win))
            {
                if (win.Equals("Survivor", StringComparison.OrdinalIgnoreCase)) survivorWins++;
                else if (win.Equals("Infected", StringComparison.OrdinalIgnoreCase)) infectedWins++;
                else if (win.Equals("DCA", StringComparison.OrdinalIgnoreCase)) dcaWins++;
            }
        }

        return Ok(new
        {
            totalUsers        = usersSnap.Count,
            totalMatches      = matchesSnap.Count,
            totalQuestions    = questionsSnap.Count,
            aiStatus = new
            {
                enabled       = aiEnabled,
                chancePercent = aiChance,
                model         = "gemini-3.6-flash"
            },
            factionWins = new
            {
                survivor = survivorWins,
                infected = infectedWins,
                dca      = dcaWins
            }
        });
    }

    // ══════════════════════════════════════════════════════════════════════
    // 2. USERS & ROLE MANAGEMENT
    // ══════════════════════════════════════════════════════════════════════

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] string? search, [FromQuery] string? role, [FromQuery] int limit = 50)
    {
        var snap = await _db.Collection("users").Limit(limit).GetSnapshotAsync();
        var list = new List<object>();

        foreach (var doc in snap.Documents)
        {
            string username = doc.TryGetValue<string>("username", out var u) ? u : "";
            string email    = doc.TryGetValue<string>("email", out var e) ? e : "";
            string userRole = doc.TryGetValue<string>("role", out var r) ? r : "Player";
            bool isBanned   = doc.TryGetValue<bool>("isBanned", out var b) && b;

            if (!string.IsNullOrWhiteSpace(search) &&
                !username.Contains(search, StringComparison.OrdinalIgnoreCase) &&
                !email.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(role) && !userRole.Equals(role, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            list.Add(new
            {
                uid         = doc.Id,
                username    = username,
                email       = email,
                avatarUrl   = doc.TryGetValue<string>("avatarUrl", out var a) ? a : "",
                eloRating   = doc.TryGetValue<double>("eloRating", out var elo) ? elo : 1000.0,
                role        = userRole,
                isBanned    = isBanned,
                createdAt   = doc.TryGetValue<Timestamp>("createdAt", out var ca) ? ca.ToDateTime() : DateTime.UtcNow,
                lastLoginAt = doc.TryGetValue<Timestamp>("lastLoginAt", out var la) ? la.ToDateTime() : DateTime.UtcNow
            });
        }

        return Ok(list);
    }

    [HttpPut("users/{uid}/role")]
    public async Task<IActionResult> UpdateUserRole(string uid, [FromBody] UpdateRoleRequest request)
    {
        if (request.Role is not ("Admin" or "Manager" or "Player"))
            return BadRequest(new { error = "Role must be Admin, Manager, or Player." });

        var docRef = _db.Collection("users").Document(uid);
        await docRef.UpdateAsync("role", request.Role);
        _logger.LogInformation("[Admin] Updated user {Uid} role to {Role}", uid, request.Role);

        return Ok(new { message = $"User role updated to {request.Role} successfully." });
    }

    [HttpPut("users/{uid}/ban")]
    public async Task<IActionResult> ToggleUserBan(string uid, [FromBody] ToggleBanRequest request)
    {
        var docRef = _db.Collection("users").Document(uid);
        await docRef.UpdateAsync("isBanned", request.IsBanned);
        _logger.LogInformation("[Admin] User {Uid} ban state set to {IsBanned}", uid, request.IsBanned);

        return Ok(new { message = request.IsBanned ? "User account has been banned." : "User account has been unbanned." });
    }

    [HttpPut("users/{uid}/elo")]
    public async Task<IActionResult> UpdateUserElo(string uid, [FromBody] UpdateEloRequest request)
    {
        var docRef = _db.Collection("users").Document(uid);
        await docRef.UpdateAsync("eloRating", request.EloRating);
        _logger.LogInformation("[Admin] User {Uid} ELO updated to {Elo}", uid, request.EloRating);

        return Ok(new { message = "User ELO rating updated successfully." });
    }

    // ══════════════════════════════════════════════════════════════════════
    // 3. AI SYSTEM CONFIGURATION & QUIZ POOL
    // ══════════════════════════════════════════════════════════════════════

    [HttpGet("config/ai")]
    public async Task<IActionResult> GetAiConfig()
    {
        var docRef = _db.Collection("system_config").Document("ai_settings");
        var snap   = await docRef.GetSnapshotAsync();

        bool aiEnabled = true;
        int  aiChance  = 10;

        if (snap.Exists)
        {
            if (snap.TryGetValue<bool>("aiEnabled", out var ae)) aiEnabled = ae;
            if (snap.TryGetValue<int>("aiChancePercent", out var ac)) aiChance = ac;
        }

        return Ok(new
        {
            aiEnabled     = aiEnabled,
            aiChancePercent = aiChance,
            modelName     = "gemini-3.6-flash"
        });
    }

    [HttpPut("config/ai")]
    public async Task<IActionResult> UpdateAiConfig([FromBody] UpdateAiConfigRequest request)
    {
        var docRef = _db.Collection("system_config").Document("ai_settings");
        await docRef.SetAsync(new Dictionary<string, object>
        {
            ["aiEnabled"]         = request.AiEnabled,
            ["aiChancePercent"]   = Math.Clamp(request.AiChancePercent, 0, 100),
            ["updatedAt"]         = Timestamp.GetCurrentTimestamp()
        }, SetOptions.MergeAll);

        _logger.LogInformation("[Admin] AI Config updated: Enabled={Enabled}, Chance={Chance}%",
            request.AiEnabled, request.AiChancePercent);

        return Ok(new { message = "AI configuration updated successfully." });
    }

    [HttpGet("quiz/pool")]
    public async Task<IActionResult> GetQuizPool([FromQuery] string? category, [FromQuery] int limit = 100)
    {
        Query query = _db.Collection("educational_content").WhereEqualTo("type", "quiz");
        if (!string.IsNullOrWhiteSpace(category)) query = query.WhereEqualTo("category", category);

        var snap = await query.Limit(limit).GetSnapshotAsync();
        var list = new List<object>();

        foreach (var doc in snap.Documents)
        {
            list.Add(new
            {
                contentId    = doc.Id,
                question     = doc.TryGetValue<string>("question", out var q) ? q : doc.TryGetValue<string>("text", out var t) ? t : "",
                options      = doc.TryGetValue<string[]>("options", out var opts) ? opts : Array.Empty<string>(),
                correctIndex = doc.TryGetValue<int>("correctIndex", out var ci) ? ci : 0,
                explanation  = doc.TryGetValue<string>("explanation", out var exp) ? exp : "",
                category     = doc.TryGetValue<string>("category", out var cat) ? cat : "general",
                aiGenerated  = doc.TryGetValue<bool>("aiGenerated", out var ai) && ai
            });
        }

        return Ok(list);
    }

    [HttpPost("quiz/generate-batch")]
    public async Task<IActionResult> GenerateBatchQuestions([FromQuery] int count = 10, [FromQuery] string? category = null)
    {
        count = Math.Clamp(count, 5, 30);
        _logger.LogInformation("[Admin] Generating batch of {Count} questions via AI...", count);

        var questions = await _ai.GenerateQuestionsAsync(count, category);
        if (questions is null || questions.Length == 0)
            return BadRequest(new { error = "AI generation failed. Please check Gemini API key or quota." });

        var batch = _db.StartBatch();
        foreach (var q in questions)
        {
            var docRef = _db.Collection("educational_content").Document($"ai_{q.ContentId}_{Guid.NewGuid():N}"[..20]);
            batch.Set(docRef, new Dictionary<string, object>
            {
                ["contentId"]    = q.ContentId,
                ["type"]         = "quiz",
                ["question"]     = q.Question,
                ["options"]      = q.Options,
                ["correctIndex"] = q.CorrectIndex,
                ["explanation"]  = q.Explanation,
                ["category"]     = q.Category,
                ["aiGenerated"]  = true,
                ["createdAt"]    = Timestamp.GetCurrentTimestamp()
            });
        }
        await batch.CommitAsync();

        return Ok(new
        {
            message = $"Successfully generated and saved {questions.Length} questions to Firestore pool.",
            generatedCount = questions.Length
        });
    }

    [HttpDelete("quiz/{contentId}")]
    public async Task<IActionResult> DeleteQuizQuestion(string contentId)
    {
        await _db.Collection("educational_content").Document(contentId).DeleteAsync();
        _logger.LogInformation("[Admin] Deleted question {Id}", contentId);
        return Ok(new { message = $"Question {contentId} deleted successfully." });
    }

    // ══════════════════════════════════════════════════════════════════════
    // 4. ITEMS & SPAWN CONFIG
    // ══════════════════════════════════════════════════════════════════════

    [HttpGet("items")]
    public async Task<IActionResult> GetItems()
    {
        var snap = await _db.Collection("items_config").GetSnapshotAsync();
        var list = snap.Documents.Select(d => new
        {
            itemId    = d.Id,
            itemType  = d.TryGetValue<string>("itemType", out var t) ? t : d.Id,
            spawnRate = d.TryGetValue<double>("spawnRate", out var r) ? r : 1.0,
            mapId     = d.TryGetValue<string>("mapId", out var m) ? m : "Map1_MedicalFacility"
        });

        return Ok(list);
    }

    [HttpPut("items/{itemId}")]
    public async Task<IActionResult> UpdateItem(string itemId, [FromBody] UpdateItemRequest request)
    {
        var docRef = _db.Collection("items_config").Document(itemId);
        await docRef.SetAsync(new Dictionary<string, object>
        {
            ["itemType"]  = request.ItemType ?? itemId,
            ["spawnRate"] = request.SpawnRate,
            ["mapId"]     = request.MapId ?? "Map1_MedicalFacility"
        }, SetOptions.MergeAll);

        return Ok(new { message = $"Item {itemId} spawn config updated." });
    }

    // ══════════════════════════════════════════════════════════════════════
    // 5. MATCH HISTORY & RANKINGS
    // ══════════════════════════════════════════════════════════════════════

    [HttpGet("matches")]
    public async Task<IActionResult> GetMatches([FromQuery] int limit = 20)
    {
        var snap = await _db.Collection("match_history").Limit(limit).GetSnapshotAsync();
        var list = snap.Documents.Select(d => new
        {
            matchId        = d.Id,
            durationSeconds= d.TryGetValue<int>("durationSeconds", out var s) ? s : 0,
            winningFaction = d.TryGetValue<string>("winningFaction", out var w) ? w : "Unknown",
            survivorEscapedCount = d.TryGetValue<int>("survivorEscapedCount", out var esc) ? esc : 0,
            containmentRate= d.TryGetValue<double>("containmentRate", out var cr) ? cr : 0.0,
            mapId          = d.TryGetValue<string>("mapId", out var m) ? m : "Map1",
            createdAt      = d.TryGetValue<Timestamp>("createdAt", out var ca) ? ca.ToDateTime() : DateTime.UtcNow
        });

        return Ok(list);
    }
}

// ── Request Models ────────────────────────────────────────────────────────
public record UpdateRoleRequest(string Role);
public record ToggleBanRequest(bool IsBanned);
public record UpdateEloRequest(double EloRating);
public record UpdateAiConfigRequest(bool AiEnabled, int AiChancePercent);
public record UpdateItemRequest(string? ItemType, double SpawnRate, string? MapId);

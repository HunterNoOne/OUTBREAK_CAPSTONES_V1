using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Outbreak.Api.DTOs.Educational;
using Outbreak.Api.Services;
using Outbreak.Api.Services.Session;

namespace Outbreak.Api.Controllers;


[ApiController]
[Route("api/admin")]
[Produces("application/json")]
[Authorize(Roles = "admin,Admin,manager,Manager")]
public class AdminController : ControllerBase
{
    private readonly FirestoreDb _db;
    private readonly IAiQuizService _ai;
    private readonly IMatchHistoryService _matches;
    private readonly EducationalService _educational;
    private readonly ISessionCache _sessionCache;
    private readonly ISessionConnectionManager _sessionConnections;
    private readonly ILogger<AdminController> _logger;

    [HttpGet("debug-set-admin/{uid}")]
    [Authorize(Roles = "admin,Admin")]
    public async Task<IActionResult> DebugSetAdmin(string uid)
    {
        if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") != "Development")
            return NotFound(new { error = "Endpoint chỉ khả dụng trong môi trường Development." });

        // Set Role Firestore
        await _db.Collection("users").Document(uid).SetAsync(
            new Dictionary<string, object> { ["role"] = "Admin" }, 
            SetOptions.MergeAll);
            
        // Set Custom Claim Firebase
        var claims = new Dictionary<string, object> { { "role", "admin" } };
        await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(uid, claims);
        
        return Ok($"Đã cấp quyền Admin thành công cho UID: {uid}. VUI LÒNG ĐĂNG XUẤT VÀ ĐĂNG NHẬP LẠI TRÊN WEB ĐỂ NHẬN TOKEN MỚI!");
    }

    public AdminController(
        FirestoreDb db,
        IAiQuizService ai,
        IMatchHistoryService matches,
        EducationalService educational,
        ISessionCache sessionCache,
        ISessionConnectionManager sessionConnections,
        ILogger<AdminController> logger)
    {
        _db = db;
        _ai = ai;
        _matches = matches;
        _educational = educational;
        _sessionCache = sessionCache;
        _sessionConnections = sessionConnections;
        _logger = logger;
    }

    [HttpGet("educational/analytics")]
    public async Task<IActionResult> GetEducationalAnalytics([FromQuery] int top = 10)
    {
        var summary = await _educational.GetQuestionAnalyticsAsync(top);
        return Ok(summary);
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

        // Thống kê tỉ lệ thắng các phe & số trận 7 ngày gần nhất (UTC+7)
        int survivorWins = 0, infectedWins = 0, dcaWins = 0;
        DateTime vnToday = DateTime.UtcNow.AddHours(7).Date;
        var dailyCounts = new Dictionary<DateTime, int>();
        for (int i = 6; i >= 0; i--)
        {
            dailyCounts[vnToday.AddDays(-i)] = 0;
        }

        foreach (var doc in matchesSnap.Documents)
        {
            if (doc.TryGetValue<string>("winningFaction", out var win))
            {
                if (win.Equals("Survivor", StringComparison.OrdinalIgnoreCase) || win.Equals("Containment", StringComparison.OrdinalIgnoreCase)) survivorWins++;
                else if (win.Equals("Infected", StringComparison.OrdinalIgnoreCase)) infectedWins++;
                else if (win.Equals("DCA", StringComparison.OrdinalIgnoreCase)) dcaWins++;
            }

            DateTime? matchUtc = null;
            if (doc.TryGetValue<Timestamp>("createdAt", out var tsCreated)) matchUtc = tsCreated.ToDateTime();
            else if (doc.TryGetValue<Timestamp>("endedAt", out var tsEnded)) matchUtc = tsEnded.ToDateTime();
            else if (doc.TryGetValue<Timestamp>("playedAt", out var tsPlayed)) matchUtc = tsPlayed.ToDateTime();

            if (matchUtc.HasValue)
            {
                DateTime matchVnDate = matchUtc.Value.AddHours(7).Date;
                if (dailyCounts.ContainsKey(matchVnDate))
                {
                    dailyCounts[matchVnDate]++;
                }
            }
        }

        var matchesByDay = dailyCounts
            .OrderBy(kv => kv.Key)
            .Select(kv => new { day = kv.Key.ToString("dd/MM"), count = kv.Value })
            .ToList();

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
            },
            matchesByDay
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
                coins        = ReadInt(doc, "coins", 0),
                totalMatches = ReadInt(doc, "totalMatches", 0),
                totalWins    = ReadInt(doc, "totalWins", 0),
                role        = userRole,
                isBanned    = isBanned,
                createdAt   = doc.TryGetValue<Timestamp>("createdAt", out var ca) ? ca.ToDateTime() : DateTime.UtcNow,
                lastLoginAt = doc.TryGetValue<Timestamp>("lastLoginAt", out var la) ? la.ToDateTime() : DateTime.UtcNow
            });
        }

        return Ok(list);
    }

    [HttpPut("users/{uid}/role")]
    [Authorize(Roles = "admin,Admin")]
    public async Task<IActionResult> UpdateUserRole(string uid, [FromBody] UpdateRoleRequest request)
    {
        if (request.Role is not ("Admin" or "Manager" or "Player"))
            return BadRequest(new { error = "Role must be Admin, Manager, or Player." });

        var docRef = _db.Collection("users").Document(uid);
        await docRef.UpdateAsync("role", request.Role);
        
        // Set Firebase Custom Claim cho JWT Token (có thể thất bại nếu User chưa đăng nhập bao giờ bên Firebase)
        try {
            var claims = new Dictionary<string, object> { { "role", request.Role.ToLower() } };
            await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(uid, claims);
        } catch (Exception ex) {
            _logger.LogWarning("Không thể cấp Custom Claim cho user {Uid}. Có thể do user này chưa liên kết với Firebase Auth. Error: {Message}", uid, ex.Message);
        }
        
        _logger.LogInformation("[Admin] Updated user {Uid} role to {Role}", uid, request.Role);

        return Ok(new { message = $"User role updated to {request.Role} successfully." });
    }

    [HttpPut("users/{uid}/ban")]
    [Authorize(Roles = "admin,Admin")]
    public async Task<IActionResult> ToggleUserBan(string uid, [FromBody] ToggleBanRequest request)
    {
        var docRef = _db.Collection("users").Document(uid);
        var updates = new Dictionary<string, object>
        {
            ["isBanned"] = request.IsBanned
        };

        if (request.IsBanned)
        {
            updates["activeSessionId"] = "";
        }

        await docRef.UpdateAsync(updates);

        _sessionCache.Invalidate(uid);
        if (request.IsBanned)
        {
            await _sessionConnections.KickAsync(uid, "banned", "Tài khoản của bạn đã bị khóa.");
        }

        // Best-effort sync with Firebase Auth (Firestore-only users should not fail)
        try
        {
            await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.UpdateUserAsync(
                new FirebaseAdmin.Auth.UserRecordArgs
                {
                    Uid = uid,
                    Disabled = request.IsBanned
                });

            if (request.IsBanned)
            {
                await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.RevokeRefreshTokensAsync(uid);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Could not sync ban state to Firebase Auth for user {Uid}: {Message}", uid, ex.Message);
        }

        _logger.LogInformation("[Admin] User {Uid} ban state set to {IsBanned}", uid, request.IsBanned);

        return Ok(new { message = request.IsBanned ? "User account has been banned." : "User account has been unbanned." });
    }

    [HttpPut("users/{uid}")]
    [Authorize(Roles = "admin,Admin")]
    public async Task<IActionResult> UpdateUser(string uid, [FromBody] UpdateAdminUserRequest request)
    {
        var (usernameValid, usernameError) = AuthSecurityHelper.ValidateUsername(request.Username, required: true);
        if (!usernameValid)
            return BadRequest(new { error = usernameError });
        if (request.Coins < 0)
            return BadRequest(new { error = "Coins cannot be negative." });
        if (request.Role is not ("Admin" or "Manager" or "Player"))
            return BadRequest(new { error = "Role must be Admin, Manager, or Player." });

        string cleanUsername = AuthSecurityHelper.NormalizeUsername(request.Username);
        var docRef = _db.Collection("users").Document(uid);
        var snap = await docRef.GetSnapshotAsync();
        if (!snap.Exists)
            return NotFound(new { error = "User not found." });

        string oldUsername = snap.TryGetValue<string>("username", out var oldU) ? oldU ?? "" : "";
        if (!await UsernameReservation.TryReserveAsync(_db, uid, cleanUsername, oldUsername))
            return Conflict(new { error = UsernameReservation.DuplicateMessage });

        var updates = new Dictionary<string, object>
        {
            ["username"] = cleanUsername,
            ["usernameLower"] = AuthSecurityHelper.ToUsernameKey(cleanUsername),
            ["coins"] = request.Coins,
            ["role"] = request.Role,
            ["isBanned"] = request.IsBanned,
            ["updatedAt"] = Timestamp.GetCurrentTimestamp()
        };

        if (request.IsBanned)
        {
            updates["activeSessionId"] = "";
        }

        await docRef.UpdateAsync(updates);
        _sessionCache.Invalidate(uid);

        if (request.IsBanned)
        {
            await _sessionConnections.KickAsync(uid, "banned", "Tài khoản của bạn đã bị khóa.");
        }
        else
        {
            await _sessionConnections.SendToUserAsync(uid, new
            {
                type = "coins_updated",
                coins = request.Coins,
                source = "admin"
            });
        }

        try
        {
            var claims = new Dictionary<string, object> { { "role", request.Role.ToLower() } };
            await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(uid, claims);
            await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.UpdateUserAsync(
                new FirebaseAdmin.Auth.UserRecordArgs
                {
                    Uid = uid,
                    DisplayName = request.Username.Trim(),
                    Disabled = request.IsBanned
                });
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Could not sync user {Uid} update to Firebase Auth: {Message}", uid, ex.Message);
        }

        _logger.LogInformation("[Admin] Updated user {Uid}: username={Username}, coins={Coins}, role={Role}, isBanned={IsBanned}",
            uid, request.Username.Trim(), request.Coins, request.Role, request.IsBanned);

        return Ok(new
        {
            uid,
            username = request.Username.Trim(),
            coins = request.Coins,
            role = request.Role,
            isBanned = request.IsBanned
        });
    }

    [HttpDelete("users/{uid}")]
    [Authorize(Roles = "admin,Admin")]
    public async Task<IActionResult> DeleteUser(string uid)
    {
        string? currentUid = User.FindFirst("user_id")?.Value ?? User.FindFirst("sub")?.Value;
        if (!string.IsNullOrEmpty(currentUid) && string.Equals(currentUid, uid, StringComparison.Ordinal))
            return BadRequest(new { error = "Cannot delete your own admin account." });

        var docRef = _db.Collection("users").Document(uid);
        var snap = await docRef.GetSnapshotAsync();
        if (!snap.Exists)
            return NotFound(new { error = "User not found." });

        string oldUsername = snap.TryGetValue<string>("username", out var oldU) ? oldU ?? "" : "";
        await docRef.DeleteAsync();
        await UsernameReservation.ReleaseAsync(_db, uid, oldUsername);
        _sessionCache.Invalidate(uid);
        await _sessionConnections.KickAsync(uid, "banned", "Tài khoản của bạn đã bị xóa bởi quản trị viên.");

        _logger.LogInformation("[Admin] Deleted user {Uid} from Firestore.", uid);
        return Ok(new { message = $"User {uid} deleted." });
    }

    public record UpdateAdminUserRequest(string Username, int Coins, string Role, bool IsBanned);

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
    [Authorize(Roles = "admin,Admin")]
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
    public async Task<IActionResult> GetQuizPool(
        [FromQuery] string? category = null,
        [FromQuery] string? search = null,
        [FromQuery] string? source = null,
        [FromQuery] string? status = null,
        [FromQuery] string? sort = null,
        [FromQuery] int limit = 200)
    {
        int clampedLimit = Math.Clamp(limit, 1, 500);
        Query query = _db.Collection("educational_content").WhereEqualTo("type", "quiz");
        if (!string.IsNullOrWhiteSpace(category)) query = query.WhereEqualTo("category", category);

        var snap = await query.GetSnapshotAsync();
        string normalizedSearch = NormalizeSearchText(search);

        var items = snap.Documents.Select(doc =>
        {
            string question = doc.TryGetValue<string>("question", out var q)
                ? q
                : doc.TryGetValue<string>("text", out var t) ? t : "";
            string[] options = doc.TryGetValue<string[]>("options", out var opts) ? opts : Array.Empty<string>();
            int correctIndex = doc.TryGetValue<int>("correctIndex", out var ci) ? ci : 0;
            string explanation = doc.TryGetValue<string>("explanation", out var exp) ? exp : "";
            string cat = doc.TryGetValue<string>("category", out var c) ? c : "general";
            bool aiGenerated = doc.TryGetValue<bool>("aiGenerated", out var ai) && ai;
            int totalAttempts = ReadInt(doc, "totalAttempts", 0);
            int correctCount = ReadInt(doc, "correctCount", 0);
            int wrongCount = ReadInt(doc, "wrongCount", 0);
            double wrongRate = QuizAnalyticsCalculator.CalculateRate(wrongCount, totalAttempts);

            return new
            {
                contentId = doc.Id,
                question,
                options,
                correctIndex,
                explanation,
                category = cat,
                aiGenerated,
                totalAttempts,
                correctCount,
                wrongCount,
                wrongRate
            };
        }).AsEnumerable();

        if (!string.IsNullOrEmpty(normalizedSearch))
        {
            items = items.Where(item =>
            {
                string haystack = NormalizeSearchText($"{item.contentId} {item.question} {string.Join(' ', item.options)} {item.explanation}");
                return haystack.Contains(normalizedSearch, StringComparison.Ordinal);
            });
        }

        if (string.Equals(source, "ai", StringComparison.OrdinalIgnoreCase))
            items = items.Where(i => i.aiGenerated);
        else if (string.Equals(source, "manual", StringComparison.OrdinalIgnoreCase))
            items = items.Where(i => !i.aiGenerated);

        if (string.Equals(status, "attempted", StringComparison.OrdinalIgnoreCase))
            items = items.Where(i => i.totalAttempts > 0);
        else if (string.Equals(status, "unattempted", StringComparison.OrdinalIgnoreCase))
            items = items.Where(i => i.totalAttempts == 0);
        else if (string.Equals(status, "high_wrong", StringComparison.OrdinalIgnoreCase))
            items = items.Where(i => i.totalAttempts > 0 && i.wrongRate >= 50d);

        items = sort?.ToLowerInvariant() switch
        {
            "most_wrong" => items.OrderByDescending(i => i.wrongCount).ThenByDescending(i => i.wrongRate),
            "most_correct" => items.OrderByDescending(i => i.correctCount).ThenByDescending(i => i.totalAttempts),
            "most_attempts" => items.OrderByDescending(i => i.totalAttempts),
            _ => items
        };

        return Ok(items.Take(clampedLimit).ToList());
    }

    private static string NormalizeSearchText(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var formD = input.Trim().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(formD.Length);
        foreach (char ch in formD)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch switch
                {
                    'đ' or 'Đ' => 'd',
                    _ => char.ToLowerInvariant(ch)
                });
            }
        }
        return sb.ToString();
    }

    [HttpPost("quiz/generate-batch")]
    [Authorize(Roles = "admin,Admin")]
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
    [Authorize(Roles = "admin,Admin")]
    public async Task<IActionResult> DeleteQuizQuestion(string contentId)
    {
        await _db.Collection("educational_content").Document(contentId).DeleteAsync();
        _logger.LogInformation("[Admin] Deleted question {Id}", contentId);
        return Ok(new { message = $"Question {contentId} deleted successfully." });
    }

    // ══════════════════════════════════════════════════════════════════════
    // 4. ITEMS & SPAWN CONFIG
    // ══════════════════════════════════════════════════════════════════════

    // API dành riêng cho Unity (Trả về format { items: [...] } để JsonUtility đọc được)
    [HttpGet("game/items")]
    [AllowAnonymous]
    public async Task<IActionResult> GetGameItems([FromQuery] string? mapId)
    {
        Query query = _db.Collection("items_config");
        if (!string.IsNullOrWhiteSpace(mapId))
        {
            query = query.WhereEqualTo("mapId", mapId);
        }

        var snap = await query.GetSnapshotAsync();
        var list = snap.Documents.Select(d => new Dictionary<string, object>
        {
            ["itemID"]    = d.Id,
            ["maxCount"]  = d.TryGetValue<int>("maxCount", out var c) ? c : 1,
            ["spawnRate"] = d.TryGetValue<double>("spawnRate", out var r) ? (float)r : 1.0f
        });

        return Ok(new Dictionary<string, object> { ["items"] = list });
    }

    [HttpGet("items")]
    public async Task<IActionResult> GetItems()
    {
        var snap = await _db.Collection("items_config").GetSnapshotAsync();
        var list = snap.Documents.Select(d => new
        {
            itemId    = d.Id,
            itemType  = d.TryGetValue<string>("itemType", out var t) ? t : d.Id,
            maxCount  = d.TryGetValue<int>("maxCount", out var c) ? c : 1,
            spawnRate = d.TryGetValue<double>("spawnRate", out var r) ? r : 1.0,
            mapId     = d.TryGetValue<string>("mapId", out var m) ? m : "Map1_MedicalFacility"
        });

        return Ok(list);
    }

    [HttpPost("items")]
    [Authorize(Roles = "admin,Admin,manager,Manager")]
    public async Task<IActionResult> CreateItem([FromBody] CreateItemRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ItemId)) return BadRequest(new { error = "ItemId is required." });
        
        var docRef = _db.Collection("items_config").Document(request.ItemId);
        await docRef.SetAsync(new Dictionary<string, object>
        {
            ["itemType"]  = request.ItemType ?? request.ItemId,
            ["maxCount"]  = request.MaxCount,
            ["spawnRate"] = request.SpawnRate,
            ["mapId"]     = request.MapId ?? "Map1_MedicalFacility"
        });

        return Ok(new { message = $"Item {request.ItemId} created." });
    }

    [HttpPut("items/{itemId}")]
    [Authorize(Roles = "admin,Admin,manager,Manager")]
    public async Task<IActionResult> UpdateItem(string itemId, [FromBody] UpdateItemRequest request)
    {
        var docRef = _db.Collection("items_config").Document(itemId);
        await docRef.SetAsync(new Dictionary<string, object>
        {
            ["itemType"]  = request.ItemType ?? itemId,
            ["maxCount"]  = request.MaxCount,
            ["spawnRate"] = request.SpawnRate,
            ["mapId"]     = request.MapId ?? "Map1_MedicalFacility"
        }, SetOptions.MergeAll);

        return Ok(new { message = $"Item {itemId} spawn config updated." });
    }

    [HttpDelete("items/{itemId}")]
    [Authorize(Roles = "admin,Admin,manager,Manager")]
    public async Task<IActionResult> DeleteItem(string itemId)
    {
        var docRef = _db.Collection("items_config").Document(itemId);
        await docRef.DeleteAsync();
        return Ok(new { message = $"Item {itemId} deleted." });
    }

    // ══════════════════════════════════════════════════════════════════════
    // 5. MATCH HISTORY & RANKINGS
    // ══════════════════════════════════════════════════════════════════════

    [HttpGet("matches")]
    public async Task<IActionResult> GetMatches([FromQuery] int limit = 20)
    {
        return Ok(await _matches.GetAdminMatchesAsync(limit));
    }

    private static int ReadInt(DocumentSnapshot doc, string field, int fallback)
    {
        return doc.ContainsField(field) ? Convert.ToInt32(doc.GetValue<object>(field)) : fallback;
    }
}

// ── Request Models ────────────────────────────────────────────────────────
public record UpdateRoleRequest(string Role);
public record ToggleBanRequest(bool IsBanned);
public record UpdateAiConfigRequest(bool AiEnabled, int AiChancePercent);
public record CreateItemRequest(string ItemId, string? ItemType, int MaxCount, double SpawnRate, string? MapId);
public record UpdateItemRequest(string? ItemType, int MaxCount, double SpawnRate, string? MapId);

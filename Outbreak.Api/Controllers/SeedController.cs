using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

/// <summary>
/// Development-only controller to seed Firestore with sample data.
/// ONLY available when ASPNETCORE_ENVIRONMENT = Development.
/// Endpoint: POST /api/dev/seed
/// </summary>
[ApiController]
[Route("api/dev")]
[Produces("application/json")]
public class SeedController : ControllerBase
{
    private readonly FirestoreDb _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<SeedController> _logger;

    public SeedController(FirestoreDb db, IWebHostEnvironment env, ILogger<SeedController> logger)
    {
        _db     = db;
        _env    = env;
        _logger = logger;
    }

    /// <summary>
    /// Seed all Firestore collections with sample data.
    /// Creates: 6 users, 6 leaderboard entries, 3 match history records,
    ///          8 items_config entries, 20 educational_content entries.
    /// Safe to run multiple times — uses SetAsync (overwrite).
    /// </summary>
    /// <response code="200">Seed completed. Returns summary of written documents.</response>
    /// <response code="403">Only available in Development environment.</response>
    [HttpPost("seed")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Seed()
    {
        if (!_env.IsDevelopment())
            return Forbid();

        _logger.LogInformation("[Seed] Starting Firestore seed...");

        var results = new List<string>();

        results.AddRange(await SeedUsers());
        results.AddRange(await SeedLeaderboard());
        results.AddRange(await SeedMatchHistory());
        results.AddRange(await SeedItemsConfig());
        results.AddRange(await SeedEducationalContent());

        _logger.LogInformation("[Seed] Done. {Count} documents written.", results.Count);

        return Ok(new
        {
            message = $"Seed complete. {results.Count} documents written.",
            documents = results
        });
    }

    // ══════════════════════════════════════════════════════════════════════
    // USERS
    // ══════════════════════════════════════════════════════════════════════

    private async Task<List<string>> SeedUsers()
    {
        var written = new List<string>();

        var users = new[]
        {
            new {
                uid = "uid_sample_001", username = "SurvivorAce",
                email = "ace@outbreak.game", avatarUrl = "https://api.dicebear.com/7.x/pixel-art/svg?seed=ace",
                provider = "password",
                createdAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-30)),
                lastLoginAt = Timestamp.GetCurrentTimestamp()
            },
            new {
                uid = "uid_sample_002", username = "InfectedZero",
                email = "zero@outbreak.game", avatarUrl = "https://api.dicebear.com/7.x/pixel-art/svg?seed=zero",
                provider = "password",
                createdAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-20)),
                lastLoginAt = Timestamp.GetCurrentTimestamp()
            },
            new {
                uid = "uid_sample_003", username = "DCA_Commander",
                email = "commander@outbreak.game", avatarUrl = "https://api.dicebear.com/7.x/pixel-art/svg?seed=commander",
                provider = "password",
                createdAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-45)),
                lastLoginAt = Timestamp.GetCurrentTimestamp()
            },
            new {
                uid = "uid_sample_004", username = "QuarantineKing",
                email = "qking@outbreak.game", avatarUrl = "https://api.dicebear.com/7.x/pixel-art/svg?seed=qking",
                provider = "password",
                createdAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-10)),
                lastLoginAt = Timestamp.GetCurrentTimestamp()
            },
            new {
                uid = "uid_sample_005", username = "VaccineHero",
                email = "hero@outbreak.game", avatarUrl = "https://api.dicebear.com/7.x/pixel-art/svg?seed=hero",
                provider = "password",
                createdAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-2)),
                lastLoginAt = Timestamp.GetCurrentTimestamp()
            },
            new {
                uid = "uid_sample_006", username = "Patient_Zero",
                email = "p0@outbreak.game", avatarUrl = "https://api.dicebear.com/7.x/pixel-art/svg?seed=p0",
                provider = "password",
                createdAt = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-60)),
                lastLoginAt = Timestamp.GetCurrentTimestamp()
            },
        };

        foreach (var u in users)
        {
            // ── 1. Create/Update account in Firebase Authentication ──────────
            try
            {
                var userRecordArgs = new FirebaseAdmin.Auth.UserRecordArgs
                {
                    Uid         = u.uid,
                    Email       = u.email,
                    DisplayName = u.username,
                    Password    = "Password123!",
                    PhotoUrl    = u.avatarUrl
                };
                await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.CreateUserAsync(userRecordArgs);
            }
            catch (FirebaseAdmin.Auth.FirebaseAuthException)
            {
                // If user already exists in Auth, ensure password is set to Password123!
                try
                {
                    var updateArgs = new FirebaseAdmin.Auth.UserRecordArgs
                    {
                        Uid      = u.uid,
                        Password = "Password123!"
                    };
                    await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.UpdateUserAsync(updateArgs);
                }
                catch { /* ignore update errors */ }
            }

            // ── 2. Create profile document in Firestore ───────────────────────
            var doc = new Dictionary<string, object>
            {
                ["uid"]         = u.uid,
                ["username"]    = u.username,
                ["email"]       = u.email,
                ["avatarUrl"]   = u.avatarUrl,
                ["coins"]        = 1000,
                ["totalMatches"] = 0,
                ["totalWins"]    = 0,
                ["provider"]    = u.provider,
                ["createdAt"]   = u.createdAt,
                ["lastLoginAt"] = u.lastLoginAt,
            };
            await _db.Collection("users").Document(u.uid).SetAsync(doc);
            written.Add($"users/{u.uid} (Auth: {u.email} / Password123!)");
        }

        return written;
    }

    // ══════════════════════════════════════════════════════════════════════
    // LEADERBOARD
    // ══════════════════════════════════════════════════════════════════════

    private async Task<List<string>> SeedLeaderboard()
    {
        var written = new List<string>();

        var entries = new[]
        {
            new { uid = "uid_sample_006", wins = 28, losses = 7,  rank = 1 },
            new { uid = "uid_sample_003", wins = 22, losses = 8,  rank = 2 },
            new { uid = "uid_sample_001", wins = 18, losses = 10, rank = 3 },
            new { uid = "uid_sample_002", wins = 14, losses = 12, rank = 4 },
            new { uid = "uid_sample_004", wins = 10, losses = 14, rank = 5 },
            new { uid = "uid_sample_005", wins = 3,  losses = 5,  rank = 6 },
        };

        foreach (var e in entries)
        {
            var doc = new Dictionary<string, object>
            {
                ["uid"]       = e.uid,
                ["wins"]      = e.wins,
                ["losses"]    = e.losses,
                ["rank"]      = e.rank,
            };
            await _db.Collection("leaderboard").Document(e.uid).SetAsync(doc);
            written.Add($"leaderboard/{e.uid}");
        }

        return written;
    }

    // ══════════════════════════════════════════════════════════════════════
    // MATCH HISTORY
    // ══════════════════════════════════════════════════════════════════════

    private async Task<List<string>> SeedMatchHistory()
    {
        var written = new List<string>();

        var matches = new[]
        {
            new {
                matchId = "match_001", winningFaction = "Survivor", endReason = "VaccineDelivered",
                durationSeconds = 720, hoursAgo = 3, escaped = 2, converted = 0, startingSurvivors = 2,
                players = new[]
                {
                    new { uid = "uid_sample_001", role = "Survivor", outcome = "Won" },
                    new { uid = "uid_sample_004", role = "Survivor", outcome = "Won" },
                    new { uid = "uid_sample_002", role = "Infected", outcome = "Lost" },
                    new { uid = "uid_sample_003", role = "DCA",      outcome = "Won" },
                }
            },
            new {
                matchId = "match_002", winningFaction = "Infected", endReason = "AllSurvivorsConverted",
                durationSeconds = 540, hoursAgo = 24, escaped = 0, converted = 2, startingSurvivors = 2,
                players = new[]
                {
                    new { uid = "uid_sample_006", role = "Infected", outcome = "Won" },
                    new { uid = "uid_sample_001", role = "Survivor", outcome = "Lost" },
                    new { uid = "uid_sample_005", role = "Survivor", outcome = "LeftEarly" },
                    new { uid = "uid_sample_003", role = "DCA",      outcome = "Lost" },
                }
            },
            new {
                matchId = "match_003", winningFaction = "DCA", endReason = "OutbreakContained",
                durationSeconds = 900, hoursAgo = 48, escaped = 1, converted = 1, startingSurvivors = 2,
                players = new[]
                {
                    new { uid = "uid_sample_003", role = "DCA",      outcome = "Won" },
                    new { uid = "uid_sample_004", role = "Survivor", outcome = "Lost" },
                    new { uid = "uid_sample_006", role = "Infected", outcome = "Lost" },
                    new { uid = "uid_sample_002", role = "Infected", outcome = "Lost" },
                }
            },
        };

        foreach (var m in matches)
        {
            DateTime endedAt = DateTime.UtcNow.AddHours(-m.hoursAgo);
            var playerList = m.players.Select(p => new Dictionary<string, object>
            {
                ["uid"]                  = p.uid,
                ["username"]             = p.uid,
                ["startingRole"]         = p.role,
                ["finalRole"]            = p.role,
                ["outcome"]              = p.outcome,
                ["tasksCompleted"]       = 0,
                ["rescues"]              = 0,
                ["downsInflicted"]       = 0,
                ["conversionsInflicted"] = 0,
                ["coinsAwarded"]         = MatchRewardCalculator.CalculateCoins(p.outcome),
            }).ToList<object>();

            var doc = new Dictionary<string, object>
            {
                ["matchId"]                 = m.matchId,
                ["mapId"]                   = "Map_bio_1_V3",
                ["mapName"]                 = "Map 1: Cơ Sở Thí Nghiệm & Sơ Tán",
                ["mode"]                    = "Standard",
                ["winningFaction"]          = m.winningFaction,
                ["endReason"]               = m.endReason,
                ["durationSeconds"]         = m.durationSeconds,
                ["startingSurvivorCount"]   = m.startingSurvivors,
                ["survivorsConvertedCount"] = m.converted,
                ["survivorsEscapedCount"]   = m.escaped,
                ["containmentRate"]         = MatchRewardCalculator.CalculateContainmentRate(m.escaped, m.startingSurvivors),
                ["playerCount"]             = m.players.Length,
                ["participantUids"]         = m.players.Select(p => p.uid).ToList(),
                ["startedAt"]               = Timestamp.FromDateTime(endedAt.AddSeconds(-m.durationSeconds)),
                ["endedAt"]                 = Timestamp.FromDateTime(endedAt),
                ["createdAt"]               = Timestamp.FromDateTime(endedAt),
                ["players"]                 = playerList,
            };

            await _db.Collection("match_history").Document(m.matchId).SetAsync(doc);
            written.Add($"match_history/{m.matchId}");
        }

        return written;
    }
    // ══════════════════════════════════════════════════════════════════════
    // ITEMS CONFIG
    // ══════════════════════════════════════════════════════════════════════

    private async Task<List<string>> SeedItemsConfig()
    {
        var written = new List<string>();

        var items = new[]
        {
            new { itemId = "item_flashlight",    itemType = "Flashlight",      spawnRate = 0.8f, mapId = "facility_map_01" },
            new { itemId = "item_repair_kit",    itemType = "RepairKit",       spawnRate = 0.6f, mapId = "facility_map_01" },
            new { itemId = "item_distraction",   itemType = "DistractionStone",spawnRate = 0.5f, mapId = "facility_map_01" },
            new { itemId = "item_vaccine",       itemType = "VaccineItem",     spawnRate = 0.3f, mapId = "facility_map_01" },
            new { itemId = "item_medkit",        itemType = "MedKit",          spawnRate = 0.4f, mapId = "facility_map_01" },
            new { itemId = "item_slowspray",     itemType = "SlowSpray",       spawnRate = 0.25f, mapId = "facility_map_01" },
            new { itemId = "item_doc_medical",   itemType = "KnowledgeDoc",   spawnRate = 1.0f, mapId = "facility_map_01" },
            new { itemId = "item_doc_research",  itemType = "KnowledgeDoc",   spawnRate = 1.0f, mapId = "facility_map_01" },
        };

        foreach (var i in items)
        {
            var doc = new Dictionary<string, object>
            {
                ["itemId"]    = i.itemId,
                ["itemType"]  = i.itemType,
                ["spawnRate"] = i.spawnRate,
                ["mapId"]     = i.mapId,
            };
            await _db.Collection("items_config").Document(i.itemId).SetAsync(doc);
            written.Add($"items_config/{i.itemId}");
        }

        return written;
    }

    // ══════════════════════════════════════════════════════════════════════
    // EDUCATIONAL CONTENT
    // ══════════════════════════════════════════════════════════════════════

    private async Task<List<string>> SeedEducationalContent()
    {
        var written = new List<string>();

        // Structured as per SRS §6.1:
        // contentId, type (tip | quiz | knowledge | didYouKnow), text, category
        var content = new[]
        {
            // ── Loading Tips ──────────────────────────────────────────────
            new {
                contentId = "tip_001", type = "tip",
                text = "Wash your hands frequently with soap and water for at least 20 seconds.",
                category = "prevention"
            },
            new {
                contentId = "tip_002", type = "tip",
                text = "Vaccination reduces the risk of severe illness and helps protect your community.",
                category = "vaccination"
            },
            new {
                contentId = "tip_003", type = "tip",
                text = "Early isolation slows disease spread and protects vulnerable individuals.",
                category = "quarantine"
            },
            new {
                contentId = "tip_004", type = "tip",
                text = "Cooperation is essential during outbreaks — share information and resources.",
                category = "cooperation"
            },
            new {
                contentId = "tip_005", type = "tip",
                text = "Wearing a mask correctly reduces transmission of respiratory diseases.",
                category = "prevention"
            },

            // ── Quiz Questions ────────────────────────────────────────────
            new {
                contentId = "quiz_001", type = "quiz",
                text = "Which action best helps reduce virus spread? (A) Isolate immediately, (B) Continue working, (C) Travel freely | Answer: A",
                category = "quarantine"
            },
            new {
                contentId = "quiz_002", type = "quiz",
                text = "What is contact tracing? (A) Finding infected people, (B) Tracking movement of exposed individuals, (C) Building hospitals | Answer: B",
                category = "contact_tracing"
            },
            new {
                contentId = "quiz_003", type = "quiz",
                text = "How long should you wash your hands? (A) 5 seconds, (B) 10 seconds, (C) 20 seconds | Answer: C",
                category = "prevention"
            },
            new {
                contentId = "quiz_004", type = "quiz",
                text = "Vaccines work by (A) killing viruses directly, (B) training your immune system, (C) blocking virus entry | Answer: B",
                category = "vaccination"
            },
            new {
                contentId = "quiz_005", type = "quiz",
                text = "What is the R0 number? (A) Death rate, (B) Average people infected by one case, (C) Recovery time | Answer: B",
                category = "epidemiology"
            },

            // ── Knowledge Archive Entries ─────────────────────────────────
            new {
                contentId = "knowledge_001", type = "knowledge",
                text = "MEDICAL REPORT: Virus Transmission — Respiratory viruses spread primarily through droplets released when an infected person coughs, sneezes, or talks. Maintaining 1–2 metres distance significantly reduces transmission risk.",
                category = "transmission"
            },
            new {
                contentId = "knowledge_002", type = "knowledge",
                text = "RESEARCH NOTE: Quarantine vs Isolation — Quarantine separates people who were exposed but may not be sick. Isolation separates people who are confirmed to be infected. Both are critical outbreak containment tools.",
                category = "quarantine"
            },
            new {
                contentId = "knowledge_003", type = "knowledge",
                text = "VIRUS JOURNAL: Herd Immunity — When enough of a population is immune (through vaccination or prior infection), the pathogen can no longer spread easily. Typically requires 60–90% immunity depending on the disease.",
                category = "vaccination"
            },
            new {
                contentId = "knowledge_004", type = "knowledge",
                text = "EMERGENCY MANUAL: Epidemic Response Phases — 1) Detection, 2) Containment, 3) Mitigation, 4) Recovery. Early detection and rapid containment are the most effective ways to limit outbreak scale.",
                category = "epidemic_response"
            },
            new {
                contentId = "knowledge_005", type = "knowledge",
                text = "RESEARCH NOTE: Contact Tracing — Identifying and monitoring people who may have been exposed to an infectious disease is one of the oldest and most effective public health tools. Digital contact tracing apps have modernised this process.",
                category = "contact_tracing"
            },

            // ── Did You Know ──────────────────────────────────────────────
            new {
                contentId = "didyouknow_001", type = "didYouKnow",
                text = "Viruses cannot reproduce on their own — they require a living host cell to replicate.",
                category = "biology"
            },
            new {
                contentId = "didyouknow_002", type = "didYouKnow",
                text = "Vaccination doesn't just protect you — it helps protect those who cannot be vaccinated, such as newborns and immunocompromised individuals.",
                category = "vaccination"
            },
            new {
                contentId = "didyouknow_003", type = "didYouKnow",
                text = "Early medical intervention during an outbreak can reduce the mortality rate by up to 50% in some diseases.",
                category = "epidemic_response"
            },
            new {
                contentId = "didyouknow_004", type = "didYouKnow",
                text = "Contact tracing during the 1918 Spanish Flu pandemic — even without modern technology — helped communities identify and isolate cases more quickly.",
                category = "contact_tracing"
            },
            new {
                contentId = "didyouknow_005", type = "didYouKnow",
                text = "The average person touches their face 23 times per hour, making hand hygiene one of the simplest and most effective disease prevention tools.",
                category = "prevention"
            },
        };

        foreach (var c in content)
        {
            var doc = new Dictionary<string, object>
            {
                ["contentId"] = c.contentId,
                ["type"]      = c.type,
                ["text"]      = c.text,
                ["category"]  = c.category,
            };
            await _db.Collection("educational_content").Document(c.contentId).SetAsync(doc);
            written.Add($"educational_content/{c.contentId}");
        }

        return written;
    }
}

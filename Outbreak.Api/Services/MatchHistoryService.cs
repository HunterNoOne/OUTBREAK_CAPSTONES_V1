using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Matches;
using Outbreak.Api.Services.Session;

namespace Outbreak.Api.Services;

public class MatchHistoryService : IMatchHistoryService
{
    private const string MatchCollection = "match_history";
    private const string UserCollection = "users";
    private const int DefaultCoins = 0;
    private const int MinLimit = 1;
    private const int MaxPlayerLimit = 50;
    private const int MaxAdminLimit = 200;

    private readonly FirestoreDb _db;
    private readonly ISessionConnectionManager _sessionConnections;
    private readonly ILogger<MatchHistoryService> _logger;

    public MatchHistoryService(
        FirestoreDb db,
        ISessionConnectionManager sessionConnections,
        ILogger<MatchHistoryService> logger)
    {
        _db = db;
        _sessionConnections = sessionConnections;
        _logger = logger;
    }

    public async Task<SubmitMatchResponse> SubmitMatchAsync(string submittedByUid, SubmitMatchRequest request)
    {
        string? error = MatchSubmissionValidator.Validate(request);
        if (error is not null) throw new MatchValidationException(error);

        string matchId = request.MatchId.Trim();
        DocumentReference matchRef = _db.Collection(MatchCollection).Document(matchId);
        List<string> participantUids = MatchRewardCalculator.GetParticipantUids(request.Players);

        var coinUpdates = new List<(string Uid, int Coins, int Delta)>();
        var response = await _db.RunTransactionAsync(async transaction =>
        {
            coinUpdates.Clear();
            DocumentSnapshot existing = await transaction.GetSnapshotAsync(matchRef);
            if (existing.Exists)
            {
                return new SubmitMatchResponse(true, true, matchId, 0, "Match already saved.");
            }

            Dictionary<string, DocumentSnapshot> users = await ReadExistingUsersAsync(transaction, participantUids);
            List<PlayerAward> awards = BuildAwards(request.Players, users.Keys.ToHashSet());

            transaction.Create(matchRef, BuildMatchDocument(matchId, submittedByUid, request, participantUids, awards));
            ApplyUserUpdates(transaction, awards, users);
            foreach (PlayerAward award in awards.Where(a => a.RewardsUser && a.Coins > 0))
                coinUpdates.Add((award.Uid, ReadUserInt(users[award.Uid], "coins", DefaultCoins) + award.Coins, award.Coins));

            return new SubmitMatchResponse(true, false, matchId, awards.Count(a => a.RewardsUser), "Match saved.");
        });

        if (!response.AlreadySaved)
        {
            foreach (var update in coinUpdates)
            {
                await _sessionConnections.SendToUserAsync(update.Uid, new
                {
                    type = "coins_updated",
                    coins = update.Coins,
                    delta = update.Delta,
                    source = "match"
                });
            }
        }

        _logger.LogInformation("[Matches] Match {MatchId} submitted by {Uid}. AlreadySaved={AlreadySaved}",
            matchId, submittedByUid, response.AlreadySaved);
        return response;
    }

    public async Task<PlayerMatchHistoryResponse> GetPlayerMatchesAsync(string uid, int limit)
    {
        int take = Math.Clamp(limit, MinLimit, MaxPlayerLimit);

        QuerySnapshot snap = await _db.Collection(MatchCollection)
            .WhereArrayContains("participantUids", uid)
            .GetSnapshotAsync();

        var matches = snap.Documents
            .Select(d => (Doc: d.ToDictionary(), d.Id))
            .OrderByDescending(x => MatchHistoryDocumentMapper.ReadSortTime(x.Doc) ?? DateTime.MinValue)
            .Select(x => MatchHistoryDocumentMapper.ToPlayerItem(x.Id, x.Doc, uid))
            .OfType<PlayerMatchHistoryItemDto>()
            .Take(take)
            .ToList();

        DocumentSnapshot userSnap = await _db.Collection(UserCollection).Document(uid).GetSnapshotAsync();
        return new PlayerMatchHistoryResponse(
            ReadUserInt(userSnap, "coins", DefaultCoins),
            ReadUserInt(userSnap, "totalMatches", 0),
            ReadUserInt(userSnap, "totalWins", 0),
            matches);
    }

    public async Task<List<AdminMatchSummaryDto>> GetAdminMatchesAsync(int limit)
    {
        int take = Math.Clamp(limit, MinLimit, MaxAdminLimit);
        QuerySnapshot snap = await _db.Collection(MatchCollection).GetSnapshotAsync();

        return snap.Documents
            .Select(d => MatchHistoryDocumentMapper.ToAdminSummary(d.Id, d.ToDictionary()))
            .OrderByDescending(m => m.CreatedAt ?? m.EndedAt ?? DateTime.MinValue)
            .Take(take)
            .ToList();
    }

    private async Task<Dictionary<string, DocumentSnapshot>> ReadExistingUsersAsync(Transaction transaction, List<string> uids)
    {
        var existing = new Dictionary<string, DocumentSnapshot>();
        foreach (string uid in uids)
        {
            DocumentSnapshot snap = await transaction.GetSnapshotAsync(_db.Collection(UserCollection).Document(uid));
            if (snap.Exists) existing[uid] = snap;
        }
        return existing;
    }

    private static List<PlayerAward> BuildAwards(IEnumerable<SubmitMatchPlayerDto> players, HashSet<string> existingUsers)
    {
        var rewarded = new HashSet<string>();
        var awards = new List<PlayerAward>();

        foreach (SubmitMatchPlayerDto player in players)
        {
            string uid = player.Uid?.Trim() ?? "";
            string outcome = MatchRewardCalculator.NormalizeOutcome(player.Outcome);
            bool rewardsUser = existingUsers.Contains(uid) && rewarded.Add(uid);
            int coins = rewardsUser ? MatchRewardCalculator.CalculateCoins(outcome) : 0;
            awards.Add(new PlayerAward(player, uid, outcome, coins, rewardsUser));
        }

        return awards;
    }

    private static Dictionary<string, object> BuildMatchDocument(
        string matchId,
        string submittedByUid,
        SubmitMatchRequest request,
        List<string> participantUids,
        List<PlayerAward> awards)
    {
        DateTime endedAt = request.EndedAtUtc ?? DateTime.UtcNow;
        DateTime startedAt = request.StartedAtUtc ?? endedAt.AddSeconds(-request.DurationSeconds);

        return new Dictionary<string, object>
        {
            ["matchId"] = matchId,
            ["mapId"] = request.MapId ?? "",
            ["mapName"] = request.MapName ?? "",
            ["mode"] = string.IsNullOrWhiteSpace(request.Mode) ? "Standard" : request.Mode,
            ["winningFaction"] = MatchRewardCalculator.NormalizeFaction(request.WinningFaction)!,
            ["endReason"] = request.EndReason ?? "",
            ["durationSeconds"] = request.DurationSeconds,
            ["startingSurvivorCount"] = request.StartingSurvivorCount,
            ["survivorsConvertedCount"] = request.SurvivorsConvertedCount,
            ["survivorsEscapedCount"] = request.SurvivorsEscapedCount,
            ["containmentRate"] = MatchRewardCalculator.CalculateContainmentRate(request.SurvivorsEscapedCount, request.StartingSurvivorCount),
            ["quizTotalCorrect"] = request.Players.Sum(p => Math.Max(0, p.QuizCorrectCount)),
            ["quizTotalWrong"] = request.Players.Sum(p => Math.Max(0, p.QuizWrongCount)),
            ["playerCount"] = request.Players.Count,
            ["participantUids"] = participantUids,
            ["startedAt"] = MatchHistoryDocumentMapper.ToTimestamp(startedAt),
            ["endedAt"] = MatchHistoryDocumentMapper.ToTimestamp(endedAt),
            ["createdAt"] = Timestamp.GetCurrentTimestamp(),
            ["submittedByUid"] = submittedByUid,
            ["players"] = awards
                .Select(a => (object)MatchHistoryDocumentMapper.BuildPlayerDocument(a.Player, a.Outcome, a.Coins))
                .ToList()
        };
    }

    private void ApplyUserUpdates(Transaction transaction, IEnumerable<PlayerAward> awards, Dictionary<string, DocumentSnapshot> users)
    {
        foreach (PlayerAward award in awards.Where(a => a.RewardsUser))
        {
            DocumentSnapshot snap = users[award.Uid];
            transaction.Update(snap.Reference, BuildUserUpdate(snap, award));
        }
    }

    private static Dictionary<string, object> BuildUserUpdate(DocumentSnapshot snap, PlayerAward award)
    {
        var update = new Dictionary<string, object>
        {
            ["totalMatches"] = ReadUserInt(snap, "totalMatches", 0) + 1,
            ["totalWins"] = ReadUserInt(snap, "totalWins", 0) + (MatchRewardCalculator.IsWin(award.Outcome) ? 1 : 0),
            ["lastUpdated"] = Timestamp.GetCurrentTimestamp()
        };

        if (award.Coins > 0)
        {
            update["coins"] = ReadUserInt(snap, "coins", DefaultCoins) + award.Coins;
        }

        return update;
    }

    private static int ReadUserInt(DocumentSnapshot snap, string field, int fallback)
    {
        if (!snap.Exists || !snap.ContainsField(field)) return fallback;
        return Convert.ToInt32(snap.GetValue<object>(field));
    }

    private sealed record PlayerAward(SubmitMatchPlayerDto Player, string Uid, string Outcome, int Coins, bool RewardsUser);
}

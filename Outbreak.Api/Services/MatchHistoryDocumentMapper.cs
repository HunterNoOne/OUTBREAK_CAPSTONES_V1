using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Matches;

namespace Outbreak.Api.Services;

public static class MatchHistoryDocumentMapper
{
    public static Dictionary<string, object> BuildPlayerDocument(SubmitMatchPlayerDto player, string outcome, int coinsAwarded)
    {
        return new Dictionary<string, object>
        {
            ["uid"] = player.Uid?.Trim() ?? "",
            ["username"] = player.Username ?? "",
            ["startingRole"] = player.StartingRole ?? "",
            ["finalRole"] = player.FinalRole ?? "",
            ["outcome"] = outcome,
            ["tasksCompleted"] = player.TasksCompleted,
            ["rescues"] = player.Rescues,
            ["downsInflicted"] = player.DownsInflicted,
            ["conversionsInflicted"] = player.ConversionsInflicted,
            ["quizCorrectCount"] = Math.Max(0, player.QuizCorrectCount),
            ["quizWrongCount"] = Math.Max(0, player.QuizWrongCount),
            ["coinsAwarded"] = coinsAwarded
        };
    }

    public static PlayerMatchHistoryItemDto? ToPlayerItem(string matchId, IDictionary<string, object> doc, string uid)
    {
        var player = FindPlayer(doc, uid);
        if (player is null) return null;

        string outcome = MatchRewardCalculator.NormalizeOutcome(ReadString(player, "outcome"));
        return new PlayerMatchHistoryItemDto(
            matchId,
            ReadString(doc, "mapId"),
            ReadString(doc, "mapName"),
            ReadString(doc, "winningFaction"),
            ReadString(doc, "endReason"),
            ReadDuration(doc),
            ReadString(player, "startingRole"),
            ReadString(player, "finalRole"),
            outcome,
            MatchRewardCalculator.IsWin(outcome),
            ReadInt(player, "coinsAwarded"),
            ReadSortTime(doc),
            ReadInt(player, "quizCorrectCount"),
            ReadInt(player, "quizWrongCount"));
    }

    public static AdminMatchSummaryDto ToAdminSummary(string matchId, IDictionary<string, object> doc)
    {
        int playerCount = ReadInt(doc, "playerCount");
        if (playerCount == 0) playerCount = ReadPlayers(doc).Count;

        int escaped = doc.ContainsKey("survivorsEscapedCount")
            ? ReadInt(doc, "survivorsEscapedCount")
            : ReadInt(doc, "survivorEscapedCount");

        return new AdminMatchSummaryDto(
            matchId,
            ReadString(doc, "mapId"),
            ReadString(doc, "mapName"),
            ReadString(doc, "mode"),
            ReadString(doc, "winningFaction", "Unknown"),
            ReadString(doc, "endReason"),
            ReadDuration(doc),
            playerCount,
            escaped,
            ReadInt(doc, "survivorsConvertedCount"),
            ReadDouble(doc, "containmentRate"),
            ReadTime(doc, "startedAt"),
            ReadTime(doc, "endedAt"),
            ReadTime(doc, "createdAt") ?? ReadTime(doc, "timestamp"),
            ReadInt(doc, "quizTotalCorrect"),
            ReadInt(doc, "quizTotalWrong"));
    }

    public static DateTime? ReadSortTime(IDictionary<string, object> doc)
    {
        return ReadTime(doc, "createdAt") ?? ReadTime(doc, "endedAt") ?? ReadTime(doc, "timestamp");
    }

    public static Timestamp ToTimestamp(DateTime value)
    {
        DateTime utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
        return Timestamp.FromDateTime(utc);
    }

    private static int ReadDuration(IDictionary<string, object> doc)
    {
        return doc.ContainsKey("durationSeconds") ? ReadInt(doc, "durationSeconds") : ReadInt(doc, "duration");
    }

    private static IDictionary<string, object>? FindPlayer(IDictionary<string, object> doc, string uid)
    {
        return ReadPlayers(doc).FirstOrDefault(p => ReadString(p, "uid") == uid);
    }

    private static List<IDictionary<string, object>> ReadPlayers(IDictionary<string, object> doc)
    {
        if (!doc.TryGetValue("players", out var raw) || raw is not IEnumerable<object> items)
            return new List<IDictionary<string, object>>();

        return items.OfType<IDictionary<string, object>>().ToList();
    }

    private static string ReadString(IDictionary<string, object> source, string key, string fallback = "")
    {
        return source.TryGetValue(key, out var value) && value is string text ? text : fallback;
    }

    private static int ReadInt(IDictionary<string, object> source, string key)
    {
        if (!source.TryGetValue(key, out var value) || value is null) return 0;
        return value switch
        {
            long l => (int)l,
            int i => i,
            double d => (int)d,
            _ => 0
        };
    }

    private static double ReadDouble(IDictionary<string, object> source, string key)
    {
        if (!source.TryGetValue(key, out var value) || value is null) return 0.0;
        return value switch
        {
            double d => d,
            long l => l,
            int i => i,
            _ => 0.0
        };
    }

    private static DateTime? ReadTime(IDictionary<string, object> source, string key)
    {
        return source.TryGetValue(key, out var value) && value is Timestamp ts ? ts.ToDateTime() : null;
    }
}

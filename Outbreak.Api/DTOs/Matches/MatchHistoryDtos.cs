namespace Outbreak.Api.DTOs.Matches;

public record SubmitMatchPlayerDto
{
    public string Uid { get; init; } = "";
    public string Username { get; init; } = "";
    public string StartingRole { get; init; } = "";
    public string FinalRole { get; init; } = "";
    public string Outcome { get; init; } = "";
    public int TasksCompleted { get; init; }
    public int Rescues { get; init; }
    public int DownsInflicted { get; init; }
    public int ConversionsInflicted { get; init; }
    public int QuizCorrectCount { get; init; }
    public int QuizWrongCount { get; init; }
}

public record SubmitMatchRequest
{
    public string MatchId { get; init; } = "";
    public string MapId { get; init; } = "";
    public string MapName { get; init; } = "";
    public string Mode { get; init; } = "Standard";
    public string WinningFaction { get; init; } = "";
    public string EndReason { get; init; } = "";
    public int DurationSeconds { get; init; }
    public int StartingSurvivorCount { get; init; }
    public int SurvivorsConvertedCount { get; init; }
    public int SurvivorsEscapedCount { get; init; }
    public DateTime? StartedAtUtc { get; init; }
    public DateTime? EndedAtUtc { get; init; }
    public List<SubmitMatchPlayerDto> Players { get; init; } = new();
}

public record SubmitMatchResponse(
    bool Success,
    bool AlreadySaved,
    string MatchId,
    int UpdatedPlayersCount,
    string Message);

public record PlayerMatchHistoryItemDto(
    string MatchId,
    string MapId,
    string MapName,
    string WinningFaction,
    string EndReason,
    int DurationSeconds,
    string Role,
    string FinalRole,
    string Outcome,
    bool IsWin,
    int CoinsAwarded,
    DateTime? EndedAtUtc,
    int QuizCorrectCount = 0,
    int QuizWrongCount = 0);

public record PlayerMatchHistoryResponse(
    int CurrentCoins,
    int TotalMatches,
    int TotalWins,
    List<PlayerMatchHistoryItemDto> Matches);

public record AdminMatchSummaryDto(
    string MatchId,
    string MapId,
    string MapName,
    string Mode,
    string WinningFaction,
    string EndReason,
    int DurationSeconds,
    int PlayerCount,
    int SurvivorEscapedCount,
    int SurvivorsConvertedCount,
    double ContainmentRate,
    DateTime? StartedAt,
    DateTime? EndedAt,
    DateTime? CreatedAt,
    int QuizTotalCorrect = 0,
    int QuizTotalWrong = 0);

using Outbreak.Api.DTOs.Matches;

namespace Outbreak.Api.Services;

public class MatchValidationException : Exception
{
    public MatchValidationException(string message) : base(message) { }
}

public static class MatchSubmissionValidator
{
    private const int MaxMatchIdLength = 128;
    private const int MaxPlayers = 32;

    public static string? Validate(SubmitMatchRequest? request)
    {
        if (request is null) return "Request body is required.";

        string? matchIdError = ValidateMatchId(request.MatchId);
        if (matchIdError is not null) return matchIdError;

        if (MatchRewardCalculator.NormalizeFaction(request.WinningFaction) is null)
            return "winningFaction must be Survivor, Infected or DCA.";

        if (request.DurationSeconds < 0)
            return "durationSeconds must be non-negative.";

        if (request.Players is null || request.Players.Count == 0)
            return "players must not be empty.";

        if (request.Players.Count > MaxPlayers)
            return $"players must not exceed {MaxPlayers}.";

        return null;
    }

    private static string? ValidateMatchId(string? matchId)
    {
        if (string.IsNullOrWhiteSpace(matchId)) return "matchId is required.";
        if (matchId.Length > MaxMatchIdLength) return "matchId is too long.";
        if (matchId.Contains('/')) return "matchId must not contain '/'.";
        return null;
    }
}

using Outbreak.Api.DTOs.Matches;

namespace Outbreak.Api.Services;

public static class MatchRewardCalculator
{
    public const int CoinsPerCompletedMatch = 10;
    public const string OutcomeWon = "Won";
    public const string OutcomeLost = "Lost";
    public const string OutcomeLeftEarly = "LeftEarly";

    private const string GuestUidPrefix = "guest_";

    public static string? NormalizeFaction(string? faction)
    {
        return faction?.Trim().ToLowerInvariant() switch
        {
            "survivor" or "containment" or "containmentwin" => "Survivor",
            "infected" or "outbreak" or "outbreakwin" => "Infected",
            "dca" => "DCA",
            _ => null
        };
    }

    public static string NormalizeOutcome(string? outcome)
    {
        return outcome?.Trim().ToLowerInvariant() switch
        {
            "won" or "win" => OutcomeWon,
            "leftearly" => OutcomeLeftEarly,
            _ => OutcomeLost
        };
    }

    public static bool IsWin(string normalizedOutcome) => normalizedOutcome == OutcomeWon;

    public static int CalculateCoins(string normalizedOutcome)
    {
        return normalizedOutcome == OutcomeLeftEarly ? 0 : CoinsPerCompletedMatch;
    }

    public static bool IsRegisteredUid(string? uid)
    {
        return !string.IsNullOrWhiteSpace(uid)
            && !uid.StartsWith(GuestUidPrefix, StringComparison.OrdinalIgnoreCase);
    }

    public static List<string> GetParticipantUids(IEnumerable<SubmitMatchPlayerDto> players)
    {
        return players
            .Select(p => p.Uid?.Trim())
            .Where(IsRegisteredUid)
            .Select(uid => uid!)
            .Distinct()
            .ToList();
    }

    public static double CalculateContainmentRate(int survivorsEscaped, int startingSurvivors)
    {
        if (startingSurvivors <= 0) return 0.0;
        double rate = (double)survivorsEscaped / startingSurvivors;
        return Math.Round(Math.Clamp(rate, 0.0, 1.0), 2);
    }
}

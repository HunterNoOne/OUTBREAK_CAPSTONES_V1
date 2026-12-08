using Outbreak.Api.DTOs.Educational;

namespace Outbreak.Api.Services;

public static class QuizAnalyticsCalculator
{
    public static double CalculateRate(int numerator, int denominator)
    {
        if (denominator <= 0) return 0d;
        return Math.Round((double)numerator * 100d / denominator, 2);
    }

    public static Dictionary<string, (int Answered, int Correct)> MergeCategoryStats(
        IReadOnlyDictionary<string, (int Answered, int Correct)> existing,
        IEnumerable<(string Category, bool IsCorrect)> results)
    {
        var merged = new Dictionary<string, (int Answered, int Correct)>(existing, StringComparer.OrdinalIgnoreCase);

        foreach (var (rawCategory, isCorrect) in results)
        {
            var category = string.IsNullOrWhiteSpace(rawCategory) ? "general" : rawCategory.Trim();
            merged.TryGetValue(category, out var current);
            merged[category] = (current.Answered + 1, current.Correct + (isCorrect ? 1 : 0));
        }

        return merged;
    }

    public static UserCategoryStatDto[] ToCategoryStatDtos(
        IReadOnlyDictionary<string, (int Answered, int Correct)> stats)
    {
        return stats
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv => new UserCategoryStatDto(
                kv.Key,
                kv.Value.Answered,
                kv.Value.Correct,
                CalculateRate(kv.Value.Correct, kv.Value.Answered)))
            .ToArray();
    }

    public static QuizAnalyticsSummaryDto BuildSummary(
        IEnumerable<QuestionAnalyticsDto> questions,
        int topN)
    {
        var all = questions.ToList();
        int clampedTop = Math.Clamp(topN, 1, 50);

        int totalAttempts = all.Sum(q => q.TotalAttempts);
        int totalCorrect = all.Sum(q => q.CorrectCount);

        var attempted = all.Where(q => q.TotalAttempts > 0).ToList();

        var mostMissed = attempted
            .OrderByDescending(q => q.WrongCount)
            .ThenByDescending(q => q.WrongRate)
            .Take(clampedTop)
            .ToArray();

        var mostAccurate = attempted
            .OrderBy(q => q.WrongRate)
            .ThenByDescending(q => q.CorrectCount)
            .Take(clampedTop)
            .ToArray();

        return new QuizAnalyticsSummaryDto(
            all.Count,
            totalAttempts,
            CalculateRate(totalCorrect, totalAttempts),
            mostMissed,
            mostAccurate);
    }
}

using Outbreak.Api.DTOs.Educational;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class QuizAnalyticsCalculatorTests
{
    [Theory]
    [InlineData(0, 0, 0d)]
    [InlineData(8, 10, 80d)]
    [InlineData(2, 3, 66.67d)]
    [InlineData(10, 10, 100d)]
    public void CalculateRate_ReturnsExpectedPercentage(int numerator, int denominator, double expected)
    {
        var actual = QuizAnalyticsCalculator.CalculateRate(numerator, denominator);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void MergeCategoryStats_AccumulatesExistingAndNewResults()
    {
        var existing = new Dictionary<string, (int Answered, int Correct)>
        {
            ["epidemiology"] = (4, 3)
        };

        var results = new[]
        {
            ("epidemiology", true),
            ("epidemiology", false),
            ("vaccination", true),
            (" ", false)
        };

        var merged = QuizAnalyticsCalculator.MergeCategoryStats(existing, results);

        Assert.Equal((6, 4), merged["epidemiology"]);
        Assert.Equal((1, 1), merged["vaccination"]);
        Assert.Equal((1, 0), merged["general"]);
    }

    [Fact]
    public void BuildSummary_RanksMostMissedAndMostAccurateExcludingZeroAttempts()
    {
        var questions = new[]
        {
            new QuestionAnalyticsDto("q1", "Q1", "epidemiology", 10, 2, 8, 80d),
            new QuestionAnalyticsDto("q2", "Q2", "vaccination", 10, 9, 1, 10d),
            new QuestionAnalyticsDto("q3", "Q3", "prevention", 0, 0, 0, 0d),
            new QuestionAnalyticsDto("q4", "Q4", "quarantine", 5, 1, 4, 80d)
        };

        var summary = QuizAnalyticsCalculator.BuildSummary(questions, 2);

        Assert.Equal(4, summary.TotalQuestions);
        Assert.Equal(25, summary.TotalAttempts);
        Assert.Equal(48d, summary.OverallAccuracyRate);
        Assert.Equal(new[] { "q1", "q4" }, summary.MostMissed.Select(q => q.ContentId).ToArray());
        Assert.Equal(new[] { "q2", "q1" }, summary.MostAccurate.Select(q => q.ContentId).ToArray());
    }
}

using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Matches;
using Outbreak.Api.Services;

namespace Outbreak.Api.Tests;

public class MatchHistoryServiceTests
{
    private static SubmitMatchRequest ValidRequest() => new()
    {
        MatchId = "match_1",
        WinningFaction = "Survivor",
        DurationSeconds = 300,
        Players = new List<SubmitMatchPlayerDto> { new() { Uid = "u1", Outcome = "Won" } }
    };

    [Fact]
    public void Validate_AcceptsValidRequest()
    {
        Assert.Null(MatchSubmissionValidator.Validate(ValidRequest()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b")]
    public void Validate_RejectsBadMatchId(string matchId)
    {
        Assert.NotNull(MatchSubmissionValidator.Validate(ValidRequest() with { MatchId = matchId }));
    }

    [Fact]
    public void Validate_RejectsUnknownFaction()
    {
        Assert.NotNull(MatchSubmissionValidator.Validate(ValidRequest() with { WinningFaction = "Zombies" }));
    }

    [Fact]
    public void Validate_RejectsNegativeDuration()
    {
        Assert.NotNull(MatchSubmissionValidator.Validate(ValidRequest() with { DurationSeconds = -1 }));
    }

    [Fact]
    public void Validate_RejectsEmptyPlayers()
    {
        Assert.NotNull(MatchSubmissionValidator.Validate(ValidRequest() with { Players = new() }));
    }

    [Fact]
    public void Validate_RejectsNullRequest()
    {
        Assert.NotNull(MatchSubmissionValidator.Validate(null));
    }

    [Theory]
    [InlineData("Won", 10)]
    [InlineData("Lost", 10)]
    [InlineData("LeftEarly", 0)]
    [InlineData("leftearly", 0)]
    public void CalculateCoins_AwardsTenExceptLeftEarly(string outcome, int expected)
    {
        string normalized = MatchRewardCalculator.NormalizeOutcome(outcome);
        Assert.Equal(expected, MatchRewardCalculator.CalculateCoins(normalized));
    }

    [Theory]
    [InlineData("Won", true)]
    [InlineData("win", true)]
    [InlineData("Lost", false)]
    [InlineData("LeftEarly", false)]
    [InlineData("garbage", false)]
    [InlineData(null, false)]
    public void IsWin_DependsOnNormalizedOutcome(string? outcome, bool expected)
    {
        Assert.Equal(expected, MatchRewardCalculator.IsWin(MatchRewardCalculator.NormalizeOutcome(outcome)));
    }

    [Theory]
    [InlineData("Survivor", "Survivor")]
    [InlineData("ContainmentWin", "Survivor")]
    [InlineData("containment", "Survivor")]
    [InlineData("OutbreakWin", "Infected")]
    [InlineData("Infected", "Infected")]
    [InlineData("dca", "DCA")]
    [InlineData("nonsense", null)]
    [InlineData(null, null)]
    public void NormalizeFaction_MapsKnownAliases(string? input, string? expected)
    {
        Assert.Equal(expected, MatchRewardCalculator.NormalizeFaction(input));
    }

    [Fact]
    public void GetParticipantUids_ExcludesGuestsBlanksAndDuplicates()
    {
        var players = new[]
        {
            new SubmitMatchPlayerDto { Uid = "u1" },
            new SubmitMatchPlayerDto { Uid = "guest_abc" },
            new SubmitMatchPlayerDto { Uid = "GUEST_xyz" },
            new SubmitMatchPlayerDto { Uid = "" },
            new SubmitMatchPlayerDto { Uid = " u2 " },
            new SubmitMatchPlayerDto { Uid = "u1" }
        };

        Assert.Equal(new[] { "u1", "u2" }, MatchRewardCalculator.GetParticipantUids(players));
    }

    [Theory]
    [InlineData(2, 3, 0.67)]
    [InlineData(0, 3, 0.0)]
    [InlineData(5, 3, 1.0)]
    [InlineData(1, 0, 0.0)]
    public void CalculateContainmentRate_IsClampedAndRounded(int escaped, int starting, double expected)
    {
        Assert.Equal(expected, MatchRewardCalculator.CalculateContainmentRate(escaped, starting));
    }

    [Fact]
    public void ToPlayerItem_MapsPlayerEntryAndWinState()
    {
        var doc = new Dictionary<string, object>
        {
            ["mapId"] = "Map_1",
            ["mapName"] = "Map One",
            ["winningFaction"] = "Survivor",
            ["endReason"] = "VaccineDelivered",
            ["durationSeconds"] = 485L,
            ["createdAt"] = Timestamp.FromDateTime(DateTime.UtcNow),
            ["players"] = new List<object>
            {
                new Dictionary<string, object> { ["uid"] = "other", ["outcome"] = "Lost" },
                new Dictionary<string, object>
                {
                    ["uid"] = "u1", ["startingRole"] = "Survivor", ["finalRole"] = "Infected",
                    ["outcome"] = "Won", ["coinsAwarded"] = 10L
                }
            }
        };

        var item = MatchHistoryDocumentMapper.ToPlayerItem("m1", doc, "u1");

        Assert.NotNull(item);
        Assert.True(item!.IsWin);
        Assert.Equal(10, item.CoinsAwarded);
        Assert.Equal(485, item.DurationSeconds);
        Assert.Equal("Survivor", item.Role);
        Assert.Equal("Infected", item.FinalRole);
        Assert.Null(MatchHistoryDocumentMapper.ToPlayerItem("m1", doc, "missing"));
    }

    [Fact]
    public void ToAdminSummary_FallsBackToLegacySeedFields()
    {
        var timestamp = Timestamp.FromDateTime(DateTime.UtcNow.AddHours(-1));
        var doc = new Dictionary<string, object>
        {
            ["winningFaction"] = "Infected",
            ["duration"] = 540L,
            ["timestamp"] = timestamp,
            ["players"] = new List<object>
            {
                new Dictionary<string, object> { ["uid"] = "a" },
                new Dictionary<string, object> { ["uid"] = "b" }
            }
        };

        var summary = MatchHistoryDocumentMapper.ToAdminSummary("legacy", doc);

        Assert.Equal(540, summary.DurationSeconds);
        Assert.Equal(2, summary.PlayerCount);
        Assert.Equal(timestamp.ToDateTime(), summary.CreatedAt);
    }

    [Fact]
    public void BuildPlayerDocument_StoresNormalizedOutcomeAndCoins()
    {
        var player = new SubmitMatchPlayerDto { Uid = " u1 ", Username = "Trieu", TasksCompleted = 3 };

        var doc = MatchHistoryDocumentMapper.BuildPlayerDocument(player, "LeftEarly", 0);

        Assert.Equal("u1", doc["uid"]);
        Assert.Equal("LeftEarly", doc["outcome"]);
        Assert.Equal(0, doc["coinsAwarded"]);
        Assert.Equal(3, doc["tasksCompleted"]);
    }
}

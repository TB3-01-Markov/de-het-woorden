using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Player;

namespace DeHetWoorden.Tests;

public class MedalsTests
{
    [Fact]
    public void Evaluate_UnlocksAndUpgradesTiersOnce()
    {
        var player = new PlayerState();
        player.Stats.BestStreak = 30;

        var first = Medals.Evaluate(player);
        var again = Medals.Evaluate(player);
        player.Stats.BestStreak = 100;
        var upgrade = Medals.Evaluate(player);

        Assert.Equal(1, Assert.Single(first, m => m.Achievement.Code == "vuurvogel").Tier);
        Assert.Empty(again);
        Assert.Equal(3, Assert.Single(upgrade).Tier);
    }

    [Fact]
    public void Describe_UsesTierThreshold() =>
        Assert.Equal("A streak of 50 correct answers in a row", Medals.Find("vuurvogel")!.Describe(1));

    [Fact]
    public void CompetitionResult_IsCountedOncePerRoom()
    {
        var player = new PlayerState();

        var first = player.ApplyCompetitionResult("HET-1234", 120, won: true, DateTime.UtcNow);
        var again = player.ApplyCompetitionResult("HET-1234", 120, won: true, DateTime.UtcNow);

        Assert.Equal(120, first.PointsAdded);
        Assert.True(first.CountedAsWin);
        Assert.Contains(first.NewMedals, m => m.Achievement.Code == "kampioen");
        Assert.Equal(0, again.PointsAdded);
        Assert.False(again.CountedAsWin);
        Assert.Equal(120, player.TotalScore);
        Assert.Equal(1, player.Stats.ChallengeWins);
    }
}

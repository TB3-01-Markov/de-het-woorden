using System.Globalization;
using DeHetWoorden.Client.Services;
using DeHetWoorden.Core.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Client;

/// <summary>Points from a challenge or a live game count once per room, whatever the interface language.</summary>
public class CompetitionRewardsTests : ClientTestBase
{
    [Theory]
    [InlineData("en-GB")]
    [InlineData("ar-SA")] // Hijri calendar by default
    [InlineData("th-TH")] // Buddhist calendar
    [InlineData("fa-IR")] // Persian calendar
    public void Keys_DoNotDependOnTheCulture(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            var time = new DateTime(2026, 12, 8, 14, 5, 0);

            Assert.Equal("c:ABC-123:202612081405", CompetitionRewards.ChallengeKey("ABC-123", time));
            Assert.Equal("l:ABC-123:20261208", CompetitionRewards.LiveKey("ABC-123", time));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public async Task SameRoomTwice_CountsOnce()
    {
        var rewards = Services.GetRequiredService<CompetitionRewards>();
        var store = Services.GetRequiredService<PlayerStore>();
        var mine = new LeaderboardEntry(Rank: 1, Guid.NewGuid(), "Anna", StatusLevel: 1, Score: 120, Correct: 10, TotalResponseMs: 9000, Finished: true);

        var first = await rewards.GiveAsync("c:ABC-123:202612081405", mine, won: true);
        var second = await rewards.GiveAsync("c:ABC-123:202612081405", mine, won: true);

        Assert.Equal(120, first.PointsAdded);
        Assert.Equal(0, second.PointsAdded);
        Assert.Equal(120, store.State.TotalScore);
    }
}

using DeHetWoorden.Core.Player;

namespace DeHetWoorden.Tests;

public class DailyRewardsTests
{
    private static readonly DateOnly Day = new(2026, 11, 27);

    [Fact]
    public void SecondSessionSameDay_GivesNothing()
    {
        var stats = new PlayerStats();

        Assert.Equal(20, DailyRewards.Apply(stats, Day));
        Assert.Equal(0, DailyRewards.Apply(stats, Day));
    }

    [Fact]
    public void ThreeDaysInARow_GivesStreakBonus()
    {
        var stats = new PlayerStats();

        DailyRewards.Apply(stats, Day);
        DailyRewards.Apply(stats, Day.AddDays(1));
        var third = DailyRewards.Apply(stats, Day.AddDays(2));

        Assert.Equal(3, stats.CurrentDayStreak);
        Assert.Equal(20 + 50, third);
    }

    [Fact]
    public void MissedDay_ResetsStreak_ButKeepsBest()
    {
        var stats = new PlayerStats();
        DailyRewards.Apply(stats, Day);
        DailyRewards.Apply(stats, Day.AddDays(1));

        DailyRewards.Apply(stats, Day.AddDays(3));

        Assert.Equal(1, stats.CurrentDayStreak);
        Assert.Equal(2, stats.BestDayStreak);
    }
}

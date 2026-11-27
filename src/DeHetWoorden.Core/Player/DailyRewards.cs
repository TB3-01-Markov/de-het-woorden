namespace DeHetWoorden.Core.Player;

/// <summary>
/// Daily bonus: +20 for the first session of the day, plus a one-time bonus when the
/// day streak reaches 3 (+50), 7 (+150) or 30 (+1000) days in a row.
/// </summary>
public static class DailyRewards
{
    public const int FirstSessionBonus = 20;

    public static int StreakBonus(int dayStreak) => dayStreak switch
    {
        3 => 50,
        7 => 150,
        30 => 1000,
        _ => 0
    };

    /// <summary>Registers training on <paramref name="today"/> and returns the bonus points (0 if already trained today).</summary>
    public static int Apply(PlayerStats stats, DateOnly today)
    {
        if (stats.LastTrainingDay == today)
        {
            return 0;
        }

        stats.CurrentDayStreak = stats.LastTrainingDay == today.AddDays(-1) ? stats.CurrentDayStreak + 1 : 1;
        stats.BestDayStreak = Math.Max(stats.BestDayStreak, stats.CurrentDayStreak);
        stats.LastTrainingDay = today;

        return FirstSessionBonus + StreakBonus(stats.CurrentDayStreak);
    }
}

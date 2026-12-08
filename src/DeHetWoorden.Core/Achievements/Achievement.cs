using DeHetWoorden.Core.Player;

namespace DeHetWoorden.Core.Achievements;

/// <summary>
/// A medal with bronze / silver / gold thresholds on one metric. Its name is Dutch in every language;
/// the description of each tier is a text in the interface language ("medal." + Code).
/// </summary>
public sealed record Achievement(
    string Code,
    string Name,
    int[] Thresholds,
    string Icon,
    bool Hidden,
    Func<PlayerState, int> Metric)
{
    /// <summary>Tier reached for a metric value: 0 = none, 1 = bronze, 2 = silver, 3 = gold.</summary>
    public int TierFor(int value) => Thresholds.Count(t => value >= t);
}

public sealed record MedalUnlock(Achievement Achievement, int Tier);

public static class Medals
{
    public static readonly IReadOnlyList<Achievement> All =
    [
        new("diminutief", "Diminutief-detective", [50, 150, 500], "magnifier", false,
            p => p.Stats.CorrectByRule.GetValueOrDefault("-je")),
        new("vuurvogel", "Vuurvogel", [25, 50, 100], "flame", false,
            p => p.Stats.BestStreak),
        new("foutloos", "Foutloos", [1, 10, 50], "check", false,
            p => p.Stats.PerfectSessions),
        new("volhouder", "Volhouder", [7, 30, 100], "calendar", false,
            p => p.Stats.BestDayStreak),
        new("bliksem", "Bliksem", [20, 30, 40], "lightning", false,
            p => p.Stats.BestBlitz),
        new("vroegevogel", "Vroege vogel", [1, 10, 30], "bird", true,
            p => p.Stats.EarlyBirdSessions),
        new("kampioen", "Kampioen", [1, 5, 20], "trophy", false,
            p => p.Stats.ChallengeWins),
    ];

    public static Achievement? Find(string code) => All.FirstOrDefault(a => a.Code == code);

    /// <summary>Updates the player's medals and returns the ones unlocked or upgraded by this call.</summary>
    public static IReadOnlyList<MedalUnlock> Evaluate(PlayerState player)
    {
        var unlocked = new List<MedalUnlock>();
        foreach (var achievement in All)
        {
            var tier = achievement.TierFor(achievement.Metric(player));
            if (tier > player.Medals.GetValueOrDefault(achievement.Code))
            {
                player.Medals[achievement.Code] = tier;
                unlocked.Add(new MedalUnlock(achievement, tier));
            }
        }

        return unlocked;
    }
}

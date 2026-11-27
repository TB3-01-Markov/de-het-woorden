using DeHetWoorden.Core.Player;

namespace DeHetWoorden.Core.Achievements;

/// <summary>A medal with bronze / silver / gold thresholds on one metric.</summary>
public sealed record Achievement(
    string Code,
    string Name,
    Func<int, string> Description,
    int[] Thresholds,
    string Icon,
    bool Hidden,
    Func<PlayerState, int> Metric)
{
    public string Describe(int tierIndex) => Description(Thresholds[Math.Clamp(tierIndex, 0, Thresholds.Length - 1)]);

    /// <summary>Tier reached for a metric value: 0 = none, 1 = bronze, 2 = silver, 3 = gold.</summary>
    public int TierFor(int value) => Thresholds.Count(t => value >= t);
}

public sealed record MedalUnlock(Achievement Achievement, int Tier);

public static class Medals
{
    public static readonly string[] TierNames = ["", "Bronze", "Silver", "Gold"];

    public static readonly IReadOnlyList<Achievement> All =
    [
        new("diminutief", "Diminutief-detective", n => $"{n} correct answers on words ending in -je", [50, 150, 500], "magnifier", false,
            p => p.Stats.CorrectByRule.GetValueOrDefault("-je")),
        new("vuurvogel", "Vuurvogel", n => $"A streak of {n} correct answers in a row", [25, 50, 100], "flame", false,
            p => p.Stats.BestStreak),
        new("foutloos", "Foutloos", n => n == 1 ? "A session of 20 words without a mistake" : $"{n} sessions of 20 words without a mistake", [1, 10, 50], "check", false,
            p => p.Stats.PerfectSessions),
        new("volhouder", "Volhouder", n => $"Train {n} days in a row", [7, 30, 100], "calendar", false,
            p => p.Stats.BestDayStreak),
        new("bliksem", "Bliksem", n => $"{n} correct words in 60 seconds", [20, 30, 40], "lightning", false,
            p => p.Stats.BestBlitz),
        new("vroegevogel", "Vroege vogel", n => n == 1 ? "Train before 8:00" : $"Train before 8:00 on {n} days", [1, 10, 30], "bird", true,
            p => p.Stats.EarlyBirdSessions),
        new("kampioen", "Kampioen", n => n == 1 ? "Win a competition" : $"Win {n} competitions", [1, 5, 20], "trophy", false,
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

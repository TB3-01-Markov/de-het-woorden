using System.Collections;
using System.Reflection;
using System.Text.Json;
using DeHetWoorden.Core.Player;
using static DeHetWoorden.Tests.TestData;

namespace DeHetWoorden.Tests;

/// <summary>
/// Every field of <see cref="PlayerStats"/> survives a sync between two devices. Written with reflection,
/// so a field added later (e.g. for a new medal) fails here until the merge knows about it.
/// </summary>
public class ProgressMergerFieldTests
{
    /// <summary>Taken from the copy that trained last, not the maximum: a streak can drop back to 1.</summary>
    private static readonly string[] FromLatestDay = [nameof(PlayerStats.CurrentDayStreak), nameof(PlayerStats.LastTrainingDay)];

    private static readonly PropertyInfo[] Properties = typeof(PlayerStats).GetProperties();

    [Fact]
    public void EveryCounter_TakesTheMaximumOfBothCopies()
    {
        var a = new PlayerStats();
        var b = new PlayerStats();
        var counters = Properties.Where(p => p.PropertyType == typeof(int) && !FromLatestDay.Contains(p.Name)).ToList();
        for (var i = 0; i < counters.Count; i++)
        {
            // Every other field is larger on the other device, so "always take one side" fails too.
            counters[i].SetValue(a, i % 2 == 0 ? 100 + i : 10 + i);
            counters[i].SetValue(b, i % 2 == 0 ? 10 + i : 100 + i);
        }

        var merged = Merge(a, b);

        Assert.NotEmpty(counters);
        Assert.All(counters, p => Assert.True((int)p.GetValue(merged)! == 100 + counters.IndexOf(p), $"{p.Name} is not the maximum"));
    }

    [Fact]
    public void DayStreak_ComesFromTheCopyThatTrainedLast()
    {
        var laptop = new PlayerStats { CurrentDayStreak = 9, LastTrainingDay = new DateOnly(2026, 12, 1) };
        var phone = new PlayerStats { CurrentDayStreak = 1, LastTrainingDay = new DateOnly(2026, 12, 5) };

        var merged = Merge(laptop, phone);

        Assert.Equal((1, new DateOnly(2026, 12, 5)), (merged.CurrentDayStreak, merged.LastTrainingDay));
    }

    [Fact]
    public void EveryCollection_IsUnitedFromBothCopies()
    {
        var a = new PlayerStats();
        var b = new PlayerStats();
        a.CorrectByRule["-je"] = 3;
        b.CorrectByRule["ge-"] = 4;
        a.Daily["2026-12-01"] = new DayTally { Correct = 1, Total = 2 };
        b.Daily["2026-12-02"] = new DayTally { Correct = 3, Total = 4 };
        a.ScoredRooms.Add("c:DE-0001:202612011200");
        b.ScoredRooms.Add("l:HET-0002:20261202");
        a.WonRooms.Add("c:DE-0003:202612011200");
        b.WonRooms.Add("l:HET-0004:20261202");

        var merged = Merge(a, b);

        var collections = Properties.Where(p => p.PropertyType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(p.PropertyType)).ToList();
        Assert.Equal(4, collections.Count); // a new collection: fill it above and check it below
        Assert.Equal(["-je", "ge-"], merged.CorrectByRule.Keys.Order());
        Assert.Equal(["2026-12-01", "2026-12-02"], merged.Daily.Keys.Order());
        Assert.Equal(2, merged.ScoredRooms.Count);
        Assert.Equal(2, merged.WonRooms.Count);
    }

    [Fact]
    public void EveryField_IsCoveredByTheseTests()
    {
        // A field of another kind needs its own rule in ProgressMerger and its own test here.
        var known = Properties.Where(p => p.PropertyType == typeof(int) || FromLatestDay.Contains(p.Name)
            || (p.PropertyType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(p.PropertyType)));

        Assert.Equal(Properties.Select(p => p.Name).Order(), known.Select(p => p.Name).Order());
    }

    [Fact]
    public void CopiesReadFromJson_AreMergedIgnoringCase()
    {
        // On the server both copies come from JSON, which loses the case-insensitive comparers.
        var stored = new PlayerState();
        stored.ProgressFor("Fiets").RecordAnswer(true, Now);
        stored.Stats.CorrectByRule["-JE"] = 5;
        var sent = new PlayerState();
        sent.ProgressFor("fiets").RecordAnswer(false, Now.AddHours(1));
        sent.Stats.CorrectByRule["-je"] = 7;

        var merged = ProgressMerger.Merge(FromJson(stored), FromJson(sent));

        Assert.Equal(1, Assert.Single(merged.Words).Value.Mistakes); // the later answer, from the phone
        Assert.Equal(7, Assert.Single(merged.Stats.CorrectByRule).Value);
    }

    private static PlayerStats Merge(PlayerStats a, PlayerStats b) =>
        ProgressMerger.Merge(new PlayerState { Stats = a }, new PlayerState { Stats = b }).Stats;

    private static PlayerState FromJson(PlayerState state) =>
        JsonSerializer.Deserialize<PlayerState>(JsonSerializer.Serialize(state))!;
}

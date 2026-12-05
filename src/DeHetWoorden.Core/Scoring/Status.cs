namespace DeHetWoorden.Core.Scoring;

/// <summary>A player status (level) unlocked at a total-score threshold.</summary>
public sealed record Status(int Level, string Name, int MinScore, string Icon);

public static class StatusLevels
{
    public static readonly IReadOnlyList<Status> All =
    [
        new(1, "Nieuwkomer", 0, "sprout"),
        new(2, "Leerling", 500, "bicycle"),
        new(3, "Kenner", 2_000, "tulip"),
        new(4, "Taalridder", 5_000, "shield"),
        new(5, "Lidwoordmeester", 15_000, "crown"),
        new(6, "De Grote Het-Held", 40_000, "windmill")
    ];

    /// <summary>Icon of a status level; unknown levels get the first icon.</summary>
    public static string IconFor(int level) => All.FirstOrDefault(s => s.Level == level)?.Icon ?? All[0].Icon;

    public static Status For(int totalScore) =>
        All.Last(s => totalScore >= s.MinScore);

    /// <summary>The next status, or null at the top level.</summary>
    public static Status? Next(int totalScore) =>
        All.FirstOrDefault(s => s.MinScore > totalScore);

    /// <summary>Progress towards the next status, 0.0–1.0 (1.0 at the top level).</summary>
    public static double ProgressToNext(int totalScore)
    {
        var current = For(totalScore);
        var next = Next(totalScore);
        if (next is null)
        {
            return 1.0;
        }

        return (double)(totalScore - current.MinScore) / (next.MinScore - current.MinScore);
    }
}

using System.Globalization;

namespace DeHetWoorden.Core.Competition;

/// <summary>Settings shared by challenges and live games, on the server and in the client.</summary>
public static class CompetitionSettings
{
    /// <summary>How many words a challenge or live game can have.</summary>
    public static readonly IReadOnlyList<int> WordCounts = [10, 20, 30];

    /// <summary>How long a challenge stays open: an hour, a day or a week.</summary>
    public static readonly IReadOnlyList<int> DurationsInHours = [1, 24, 168];

    /// <summary>Seconds per word in a live game that the server accepts.</summary>
    public const int MinSecondsPerWord = 5;

    /// <inheritdoc cref="MinSecondsPerWord"/>
    public const int MaxSecondsPerWord = 30;

    /// <summary>Seconds per word the live game form offers (all within the accepted range).</summary>
    public static readonly IReadOnlyList<int> SecondsPerWordChoices = [5, 10, 15, 20];

    /// <summary>English text of the "invalid settings" error for the word count.</summary>
    public static string WordCountRule => $"Word count must be {OneOf(WordCounts)}.";

    /// <summary>English text of the "invalid settings" error for the challenge duration.</summary>
    public static string DurationRule => $"Duration must be {OneOf(DurationsInHours)} hours.";

    /// <summary>English text of the "invalid settings" error for the time per word.</summary>
    public static string SecondsPerWordRule =>
        string.Create(CultureInfo.InvariantCulture, $"Time per word must be {MinSecondsPerWord}–{MaxSecondsPerWord} seconds.");

    public static bool IsValidSecondsPerWord(int seconds) => seconds is >= MinSecondsPerWord and <= MaxSecondsPerWord;

    /// <summary>"10, 20 or 30".</summary>
    private static string OneOf(IReadOnlyList<int> values) =>
        string.Join(", ", values.Take(values.Count - 1).Select(v => v.ToString(CultureInfo.InvariantCulture)))
        + " or " + values[^1].ToString(CultureInfo.InvariantCulture);
}

using System.Text.Json.Serialization;

namespace DeHetWoorden.Core.Progress;

/// <summary>
/// Leitner-box progress for one word. Box 1 = new or recently missed, box 5 = learned.
/// A correct answer moves the word one box up, a wrong answer sends it back to box 1.
/// </summary>
public sealed class WordProgress
{
    public const int MinBox = 1;
    public const int MaxBox = 5;

    /// <summary>Days until the next review, per box (index 0 = box 1).</summary>
    private static readonly int[] IntervalDays = [0, 1, 3, 7, 21];

    public WordProgress()
    {
    }

    [JsonConstructor]
    public WordProgress(int box, DateTime nextReviewAt, int mistakes, int correctCount, DateTime? lastAnsweredAt)
    {
        Box = Math.Clamp(box, MinBox, MaxBox);
        NextReviewAt = nextReviewAt;
        Mistakes = Math.Max(0, mistakes);
        CorrectCount = Math.Max(0, correctCount);
        LastAnsweredAt = lastAnsweredAt;
    }

    public int Box { get; private set; } = MinBox;
    public DateTime NextReviewAt { get; private set; } = DateTime.MinValue;
    public int Mistakes { get; private set; }
    public int CorrectCount { get; private set; }
    public DateTime? LastAnsweredAt { get; private set; }

    /// <summary>True if the word has been answered wrong at least once.</summary>
    [JsonIgnore]
    public bool WasEverMissed => Mistakes > 0;

    [JsonIgnore]
    public bool IsLearned => Box == MaxBox;

    /// <summary>A mistake still to fix: answered wrong at least once and not learned yet ("Practise mistakes").</summary>
    public bool IsOpenMistake => WasEverMissed && !IsLearned;

    public bool IsDue(DateTime now) => now >= NextReviewAt;

    public void RecordAnswer(bool correct, DateTime now)
    {
        if (correct)
        {
            Box = Math.Min(Box + 1, MaxBox);
            CorrectCount++;
        }
        else
        {
            Box = MinBox;
            Mistakes++;
        }

        LastAnsweredAt = now;
        NextReviewAt = now.AddDays(IntervalDays[Box - 1]);
    }

    public WordProgress Clone() => new(Box, NextReviewAt, Mistakes, CorrectCount, LastAnsweredAt);
}

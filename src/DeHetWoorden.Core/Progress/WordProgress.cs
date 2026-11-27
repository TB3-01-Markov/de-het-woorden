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

    public int Box { get; private set; } = MinBox;
    public DateTime NextReviewAt { get; private set; } = DateTime.MinValue;
    public int Mistakes { get; private set; }

    /// <summary>True if the word has been answered wrong at least once.</summary>
    public bool WasEverMissed => Mistakes > 0;

    public bool IsLearned => Box == MaxBox;

    public bool IsDue(DateTime now) => now >= NextReviewAt;

    public void RecordAnswer(bool correct, DateTime now)
    {
        if (correct)
        {
            Box = Math.Min(Box + 1, MaxBox);
        }
        else
        {
            Box = MinBox;
            Mistakes++;
        }

        NextReviewAt = now.AddDays(IntervalDays[Box - 1]);
    }
}

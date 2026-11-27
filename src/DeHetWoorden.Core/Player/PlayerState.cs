using DeHetWoorden.Core.Progress;

namespace DeHetWoorden.Core.Player;

/// <summary>Everything the app knows about one player. Stored in the browser; synced to the server with an account.</summary>
public sealed class PlayerState
{
    public Guid PlayerId { get; set; } = Guid.NewGuid();
    public string? Nickname { get; set; }
    public int TotalScore { get; set; }

    /// <summary>Progress per word, keyed by the word text (lower case).</summary>
    public Dictionary<string, WordProgress> Words { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public PlayerStats Stats { get; set; } = new();

    /// <summary>Earned medals: achievement code → tier (1 = bronze, 2 = silver, 3 = gold).</summary>
    public Dictionary<string, int> Medals { get; set; } = new();

    public DateTime UpdatedAt { get; set; }

    public WordProgress ProgressFor(string word)
    {
        if (!Words.TryGetValue(word, out var progress))
        {
            progress = new WordProgress();
            Words[word] = progress;
        }

        return progress;
    }
}

public sealed class PlayerStats
{
    public int TotalAnswers { get; set; }
    public int TotalCorrect { get; set; }
    public int BestStreak { get; set; }
    public int PerfectSessions { get; set; }
    public int CurrentDayStreak { get; set; }
    public int BestDayStreak { get; set; }
    public DateOnly? LastTrainingDay { get; set; }
    public int BestBlitz { get; set; }
    public int EarlyBirdSessions { get; set; }
    public int ChallengeWins { get; set; }

    /// <summary>Correct answers per rule tag, e.g. "-je" → 42.</summary>
    public Dictionary<string, int> CorrectByRule { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Answers per day, key yyyy-MM-dd.</summary>
    public Dictionary<string, DayTally> Daily { get; set; } = new();

    /// <summary>Rooms whose points were already added to the total score.</summary>
    public HashSet<string> ScoredRooms { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Rooms already counted as a win.</summary>
    public HashSet<string> WonRooms { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class DayTally
{
    public int Correct { get; set; }
    public int Total { get; set; }
}

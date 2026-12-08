using System.Globalization;
using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Player;
using DeHetWoorden.Core.Scoring;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Core.Training;

public sealed record AnswerResult(
    bool Correct,
    TrainingItem Item,
    int Points,
    int Streak,
    double Multiplier,
    RuleInfo? Rule,
    int DailyBonus,
    Status? LevelUp,
    IReadOnlyList<MedalUnlock> NewMedals);

public sealed record SessionSummary(
    TrainingMode Mode,
    int Answered,
    int Correct,
    int Points,
    int BestStreak,
    IReadOnlyList<Word> Mistakes,
    bool Perfect,
    bool NewBlitzRecord,
    IReadOnlyList<MedalUnlock> NewMedals)
{
    public double Accuracy => Answered == 0 ? 0 : (double)Correct / Answered;
}

/// <summary>
/// Runs one training session and applies its effects to the player: word progress,
/// points, statistics, daily bonus, statuses and medals.
/// </summary>
public sealed class TrainingSession
{
    private readonly PlayerState _player;
    private readonly List<Word> _mistakes = [];
    private bool _started;
    private SessionSummary? _summary;

    /// <summary>A first session of the day that starts before this hour (local time) counts for the "early bird" medal.</summary>
    public const int EarlyBirdHour = 8;

    public TrainingSession(PlayerState player, IReadOnlyList<TrainingItem> items, TrainingMode mode)
    {
        _player = player;
        Items = items;
        Mode = mode;
    }

    public IReadOnlyList<TrainingItem> Items { get; }
    public TrainingMode Mode { get; }
    public int Index { get; private set; }
    public int Streak { get; private set; }
    public int BestStreak { get; private set; }
    public int Correct { get; private set; }
    public int Points { get; private set; }

    public bool IsFinished => _summary is not null || Index >= Items.Count;
    public TrainingItem? Current => Index < Items.Count ? Items[Index] : null;

    public AnswerResult Answer(Article chosen, TimeSpan responseTime, DateTime now)
    {
        var item = Current ?? throw new InvalidOperationException("The session is finished.");
        if (_summary is not null)
        {
            throw new InvalidOperationException("The session is finished.");
        }

        var dailyBonus = StartSession(now);
        var word = item.Word;
        var progress = _player.ProgressFor(word.Text);
        var wasMissedBefore = progress.WasEverMissed;
        var correct = chosen == word.Article;

        Streak = correct ? Streak + 1 : 0;
        BestStreak = Math.Max(BestStreak, Streak);
        var points = ScoreCalculator.Calculate(correct, responseTime, Streak, wasMissedBefore);
        progress.RecordAnswer(correct, now);
        RecordStats(word, correct, now);
        if (correct)
        {
            Correct++;
        }
        else
        {
            _mistakes.Add(word);
        }

        var levelUp = _player.AddScore(points + dailyBonus);
        Points += points + dailyBonus;
        _player.UpdatedAt = now;
        Index++;

        return new AnswerResult(
            correct, item, points, Streak, ScoreCalculator.StreakMultiplier(Streak),
            Rules.Find(word.RuleTag), dailyBonus, levelUp, Medals.Evaluate(_player));
    }

    /// <summary>Ends the session (also early, e.g. when the Blitz timer runs out). Safe to call twice.</summary>
    /// <summary>The first answer of a session may bring the daily bonus, and counts for the early-bird medal.</summary>
    private int StartSession(DateTime now)
    {
        if (_started)
        {
            return 0;
        }

        _started = true;
        var dailyBonus = DailyRewards.Apply(_player.Stats, DateOnly.FromDateTime(now));
        if (dailyBonus > 0 && now.Hour < EarlyBirdHour)
        {
            _player.Stats.EarlyBirdSessions++;
        }

        return dailyBonus;
    }

    /// <summary>Counts an answer in the player's statistics: totals, best streak, the day's tally, correct answers per rule.</summary>
    private void RecordStats(Word word, bool correct, DateTime now)
    {
        var stats = _player.Stats;
        stats.TotalAnswers++;
        stats.BestStreak = Math.Max(stats.BestStreak, Streak);
        var dayKey = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (!stats.Daily.TryGetValue(dayKey, out var tally))
        {
            tally = new DayTally();
            stats.Daily[dayKey] = tally;
        }

        tally.Total++;
        if (!correct)
        {
            return;
        }

        stats.TotalCorrect++;
        tally.Correct++;
        if (word.RuleTag is not null)
        {
            stats.CorrectByRule[word.RuleTag] = stats.CorrectByRule.GetValueOrDefault(word.RuleTag) + 1;
        }
    }

    public SessionSummary Finish(DateTime now)
    {
        if (_summary is not null)
        {
            return _summary;
        }

        var answered = Index;
        var perfect = Mode != TrainingMode.Blitz
                      && answered >= SessionPlanner.DefaultSessionSize
                      && answered == Items.Count
                      && _mistakes.Count == 0;
        if (perfect)
        {
            _player.Stats.PerfectSessions++;
        }

        var newBlitzRecord = false;
        if (Mode == TrainingMode.Blitz && Correct > _player.Stats.BestBlitz)
        {
            _player.Stats.BestBlitz = Correct;
            newBlitzRecord = true;
        }

        _player.UpdatedAt = now;
        _summary = new SessionSummary(
            Mode, answered, Correct, Points, BestStreak,
            _mistakes.DistinctBy(w => w.Text).ToList(), perfect, newBlitzRecord, Medals.Evaluate(_player));
        return _summary;
    }
}

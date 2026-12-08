using System.Globalization;
using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Progress;
using DeHetWoorden.Core.Scoring;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Core.Player;

public sealed record CompetitionReward(int PointsAdded, Status? LevelUp, bool CountedAsWin, IReadOnlyList<MedalUnlock> NewMedals);

public static class PlayerProgressExtensions
{
    /// <summary>Adds points earned in a competition room once, and counts a win once (US-25).</summary>
    public static CompetitionReward ApplyCompetitionResult(this PlayerState player, string roomCode, int points, bool won, DateTime now)
    {
        var added = 0;
        Status? levelUp = null;
        if (player.Stats.ScoredRooms.Add(roomCode))
        {
            levelUp = player.AddScore(points);
            added = points;
        }

        var counted = won && player.Stats.WonRooms.Add(roomCode);
        if (counted)
        {
            player.Stats.ChallengeWins++;
        }

        player.UpdatedAt = now;
        return new CompetitionReward(added, levelUp, counted, Medals.Evaluate(player));
    }

    /// <summary>Adds points to the total score and returns the new status when the player reached one.</summary>
    public static Status? AddScore(this PlayerState player, int points)
    {
        var before = StatusLevels.For(player.TotalScore);
        player.TotalScore += points;
        var after = StatusLevels.For(player.TotalScore);
        return after.Level > before.Level ? after : null;
    }

    public static int LearnedCount(this PlayerState player) => player.Words.Values.Count(p => p.IsLearned);

    /// <summary>Words the player still has to fix (see <see cref="WordProgress.IsOpenMistake"/>).</summary>
    public static int OpenMistakeCount(this PlayerState player) => player.Words.Values.Count(p => p.IsOpenMistake);

    /// <summary>Accuracy over the last <paramref name="days"/> days, or null without answers.</summary>
    public static double? Accuracy(this PlayerState player, DateOnly today, int days)
    {
        var correct = 0;
        var total = 0;
        for (var i = 0; i < days; i++)
        {
            if (player.Stats.Daily.TryGetValue(today.AddDays(-i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), out var tally))
            {
                correct += tally.Correct;
                total += tally.Total;
            }
        }

        return total == 0 ? null : (double)correct / total;
    }

    /// <summary>Words with the most mistakes, hardest first.</summary>
    public static IReadOnlyList<(Word Word, int Mistakes)> HardestWords(this PlayerState player, IEnumerable<Word> words, int count) =>
        words.Select(w => (Word: w, Mistakes: player.Words.TryGetValue(w.Text, out var p) ? p.Mistakes : 0))
            .Where(x => x.Mistakes > 0)
            .OrderByDescending(x => x.Mistakes)
            .ThenBy(x => x.Word.Text)
            .Take(count)
            .ToList();
}

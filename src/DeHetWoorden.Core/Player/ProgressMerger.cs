using DeHetWoorden.Core.Progress;

namespace DeHetWoorden.Core.Player;

/// <summary>
/// Merges two copies of a player's progress (e.g. laptop and phone).
/// Per word the most recently answered copy wins; counters and medals take the maximum.
/// </summary>
public static class ProgressMerger
{
    public static PlayerState Merge(PlayerState server, PlayerState local)
    {
        var merged = new PlayerState
        {
            PlayerId = server.PlayerId,
            Nickname = local.Nickname ?? server.Nickname,
            TotalScore = Math.Max(server.TotalScore, local.TotalScore),
            UpdatedAt = server.UpdatedAt > local.UpdatedAt ? server.UpdatedAt : local.UpdatedAt,
        };

        var serverWords = IgnoringCase(server.Words);
        var localWords = IgnoringCase(local.Words);
        foreach (var key in serverWords.Keys.Union(localWords.Keys, StringComparer.OrdinalIgnoreCase))
        {
            serverWords.TryGetValue(key, out var a);
            localWords.TryGetValue(key, out var b);
            merged.Words[key] = Latest(a, b).Clone();
        }

        foreach (var code in server.Medals.Keys.Union(local.Medals.Keys))
        {
            merged.Medals[code] = Math.Max(server.Medals.GetValueOrDefault(code), local.Medals.GetValueOrDefault(code));
        }

        merged.Stats = MergeStats(server.Stats, local.Stats);
        return merged;
    }

    /// <summary>
    /// A copy read from JSON (on the server: both of them) has lost its case-insensitive comparer,
    /// so "Fiets" and "fiets" would not find each other. Look keys up ignoring case anyway.
    /// </summary>
    private static Dictionary<string, T> IgnoringCase<T>(Dictionary<string, T> source)
    {
        var result = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in source)
        {
            result[key] = value;
        }

        return result;
    }

    private static WordProgress Latest(WordProgress? a, WordProgress? b)
    {
        if (a is null) return b!;
        if (b is null) return a;
        return (b.LastAnsweredAt ?? DateTime.MinValue) > (a.LastAnsweredAt ?? DateTime.MinValue) ? b : a;
    }

    private static PlayerStats MergeStats(PlayerStats a, PlayerStats b)
    {
        var latestDay = Nullable.Compare(a.LastTrainingDay, b.LastTrainingDay) >= 0 ? a : b;
        var stats = new PlayerStats
        {
            TotalAnswers = Math.Max(a.TotalAnswers, b.TotalAnswers),
            TotalCorrect = Math.Max(a.TotalCorrect, b.TotalCorrect),
            BestStreak = Math.Max(a.BestStreak, b.BestStreak),
            PerfectSessions = Math.Max(a.PerfectSessions, b.PerfectSessions),
            LastTrainingDay = latestDay.LastTrainingDay,
            CurrentDayStreak = latestDay.CurrentDayStreak,
            BestDayStreak = Math.Max(a.BestDayStreak, b.BestDayStreak),
            BestBlitz = Math.Max(a.BestBlitz, b.BestBlitz),
            EarlyBirdSessions = Math.Max(a.EarlyBirdSessions, b.EarlyBirdSessions),
            ChallengeWins = Math.Max(a.ChallengeWins, b.ChallengeWins),
        };

        var rulesA = IgnoringCase(a.CorrectByRule);
        var rulesB = IgnoringCase(b.CorrectByRule);
        foreach (var tag in rulesA.Keys.Union(rulesB.Keys, StringComparer.OrdinalIgnoreCase))
        {
            stats.CorrectByRule[tag] = Math.Max(rulesA.GetValueOrDefault(tag), rulesB.GetValueOrDefault(tag));
        }

        foreach (var day in a.Daily.Keys.Union(b.Daily.Keys))
        {
            var x = a.Daily.GetValueOrDefault(day) ?? new DayTally();
            var y = b.Daily.GetValueOrDefault(day) ?? new DayTally();
            stats.Daily[day] = x.Total >= y.Total ? new DayTally { Correct = x.Correct, Total = x.Total } : new DayTally { Correct = y.Correct, Total = y.Total };
        }

        stats.ScoredRooms.UnionWith(a.ScoredRooms);
        stats.ScoredRooms.UnionWith(b.ScoredRooms);
        stats.WonRooms.UnionWith(a.WonRooms);
        stats.WonRooms.UnionWith(b.WonRooms);
        return stats;
    }
}

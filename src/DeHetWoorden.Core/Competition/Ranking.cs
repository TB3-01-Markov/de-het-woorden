using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Core.Competition;

public static class Ranking
{
    /// <summary>Highest score first; on equal score the faster player (less total answer time) wins.</summary>
    public static IReadOnlyList<LeaderboardEntry> Rank(
        IEnumerable<(Guid PlayerId, string Nickname, int StatusLevel, int Score, int Correct, long TotalResponseMs, bool Finished)> rows) =>
        rows.OrderByDescending(r => r.Score)
            .ThenBy(r => r.TotalResponseMs)
            .ThenBy(r => r.Nickname, StringComparer.OrdinalIgnoreCase)
            .Select((r, i) => new LeaderboardEntry(i + 1, r.PlayerId, r.Nickname, r.StatusLevel, r.Score, r.Correct, r.TotalResponseMs, r.Finished))
            .ToList();
}

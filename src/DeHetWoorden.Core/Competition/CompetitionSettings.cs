namespace DeHetWoorden.Core.Competition;

/// <summary>Settings shared by challenges and live games, on the server and in the client.</summary>
public static class CompetitionSettings
{
    /// <summary>How many words a challenge or live game can have.</summary>
    public static readonly IReadOnlyList<int> WordCounts = [10, 20, 30];
}

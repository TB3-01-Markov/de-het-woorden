using DeHetWoorden.Core.Scoring;

namespace DeHetWoorden.Core.Competition;

/// <summary>One answer in a competition (challenge or live game): the new streak, then the points.</summary>
public static class CompetitionScoring
{
    public static (int Streak, int Points) Score(bool correct, TimeSpan responseTime, int streakBefore)
    {
        var streak = correct ? streakBefore + 1 : 0;
        return (streak, ScoreCalculator.Calculate(correct, responseTime, streak, wasMissedBefore: false));
    }
}

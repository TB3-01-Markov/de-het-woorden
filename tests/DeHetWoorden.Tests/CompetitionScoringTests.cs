using DeHetWoorden.Core.Competition;

namespace DeHetWoorden.Tests;

/// <summary>Challenges and live games score an answer the same way.</summary>
public class CompetitionScoringTests
{
    [Fact]
    public void RightAnswer_GrowsTheStreak_AndScores() =>
        Assert.Equal((3, 15), Score(correct: true, seconds: 0, streakBefore: 2)); // 10 + full speed bonus

    [Fact]
    public void TheStreakIsCountedWithThisAnswer() =>
        Assert.Equal((10, 23), Score(correct: true, seconds: 0, streakBefore: 9)); // 10th in a row: ×1.5

    [Fact]
    public void WrongAnswer_ResetsTheStreak_AndScoresNothing() =>
        Assert.Equal((0, 0), Score(correct: false, seconds: 0, streakBefore: 7));

    private static (int, int) Score(bool correct, double seconds, int streakBefore) =>
        CompetitionScoring.Score(correct, TimeSpan.FromSeconds(seconds), streakBefore);
}

using DeHetWoorden.Core.Scoring;

namespace DeHetWoorden.Tests;

public class ScoreCalculatorTests
{
    private static TimeSpan Seconds(double s) => TimeSpan.FromSeconds(s);

    [Fact]
    public void WrongAnswer_GivesZero() =>
        Assert.Equal(0, ScoreCalculator.Calculate(false, Seconds(0.5), streak: 0, wasMissedBefore: false));

    [Theory]
    [InlineData(3.0, 10)] // no speed bonus
    [InlineData(2.0, 10)] // bonus window ends at 2 s
    [InlineData(1.0, 13)] // 10 + ceil(2.5)
    [InlineData(0.0, 15)] // full bonus
    [InlineData(-3.0, 15)] // device clock went back: still at most the full bonus
    public void CorrectAnswer_AddsSpeedBonus(double seconds, int expected) =>
        Assert.Equal(expected, ScoreCalculator.Calculate(true, Seconds(seconds), streak: 1, wasMissedBefore: false));

    [Theory]
    [InlineData(9, 10)]
    [InlineData(10, 15)]
    [InlineData(25, 20)]
    public void Streak_MultipliesPoints(int streak, int expected) =>
        Assert.Equal(expected, ScoreCalculator.Calculate(true, Seconds(3), streak, wasMissedBefore: false));

    [Fact]
    public void PreviouslyMissedWord_AddsComebackBonusAfterMultiplier() =>
        Assert.Equal(25, ScoreCalculator.Calculate(true, Seconds(3), streak: 25, wasMissedBefore: true));
}

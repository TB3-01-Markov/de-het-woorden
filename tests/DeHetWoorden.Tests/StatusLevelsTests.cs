using DeHetWoorden.Core.Scoring;

namespace DeHetWoorden.Tests;

public class StatusLevelsTests
{
    [Theory]
    [InlineData(0, "Nieuwkomer")]
    [InlineData(499, "Nieuwkomer")]
    [InlineData(500, "Leerling")]
    [InlineData(15_000, "Lidwoordmeester")]
    [InlineData(1_000_000, "De Grote Het-Held")]
    public void For_ReturnsStatusForScore(int score, string expected) =>
        Assert.Equal(expected, StatusLevels.For(score).Name);

    [Fact]
    public void ProgressToNext_IsFractionBetweenThresholds() =>
        Assert.Equal(0.5, StatusLevels.ProgressToNext(1_250), precision: 9);

    [Fact]
    public void TopLevel_HasNoNextStatus()
    {
        Assert.Null(StatusLevels.Next(40_000));
        Assert.Equal(1.0, StatusLevels.ProgressToNext(40_000));
    }
}

using DeHetWoorden.Client.Services;

namespace DeHetWoorden.Tests;

public class BuildInfoTests
{
    [Fact]
    public void Parse_ReadsTheDateWrittenByTheBuild() =>
        Assert.Equal(new DateOnly(2026, 12, 8), BuildInfo.Parse("2026-12-08"));

    [Theory]
    [InlineData(null)]       // local Debug build: no date written
    [InlineData("")]
    [InlineData("08/12/2026")]
    public void Parse_ReturnsNull_WhenThereIsNoUsableDate(string? value) => Assert.Null(BuildInfo.Parse(value));
}

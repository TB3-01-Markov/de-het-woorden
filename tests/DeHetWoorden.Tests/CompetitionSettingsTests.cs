using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Player;
using DeHetWoorden.Core.Progress;

namespace DeHetWoorden.Tests;

/// <summary>Each competition rule lives in one place; the error texts the API sends are built from it.</summary>
public class CompetitionSettingsTests
{
    [Fact]
    public void ErrorTexts_AreBuiltFromTheSettings_AndStayAsTheyWere()
    {
        Assert.Equal("Word count must be 10, 20 or 30.", CompetitionSettings.WordCountRule);
        Assert.Equal("Duration must be 1, 24 or 168 hours.", CompetitionSettings.DurationRule);
        Assert.Equal("Time per word must be 5–30 seconds.", CompetitionSettings.SecondsPerWordRule);
    }

    [Fact]
    public void FormChoices_AreAllAccepted()
    {
        Assert.All(CompetitionSettings.SecondsPerWordChoices, s => Assert.True(CompetitionSettings.IsValidSecondsPerWord(s)));
        Assert.False(CompetitionSettings.IsValidSecondsPerWord(CompetitionSettings.MinSecondsPerWord - 1));
        Assert.False(CompetitionSettings.IsValidSecondsPerWord(CompetitionSettings.MaxSecondsPerWord + 1));
    }

    [Theory]
    [InlineData(1, CompetitionSettings.MinSecondsPerWord)]
    [InlineData(99, CompetitionSettings.MaxSecondsPerWord)]
    [InlineData(15, 15)]
    public void LiveGame_KeepsTimePerWord_InTheSameRange(int asked, int expected)
    {
        var game = new LiveGame("HET-0001", "token", [new("huis", DeHetWoorden.Core.Words.Article.Het, "house")], asked);

        Assert.Equal(expected, game.SecondsPerWord);
    }

    [Fact]
    public void OpenMistakes_AreMissedAndNotYetLearned()
    {
        var player = new PlayerState();
        player.Words["huis"] = Progress(box: 1, mistakes: 1);                    // open mistake
        player.Words["deur"] = Progress(box: WordProgress.MaxBox, mistakes: 2);  // fixed: learned since
        player.Words["boom"] = Progress(box: 2, mistakes: 0);                    // never wrong

        Assert.Equal(1, player.OpenMistakeCount());
    }

    [Fact]
    public void AddScore_ReturnsTheNewStatus_OnlyWhenOneIsReached()
    {
        var player = new PlayerState();

        var next = DeHetWoorden.Core.Scoring.StatusLevels.All[1];

        Assert.Null(player.AddScore(next.MinScore - 1));
        Assert.Equal(next, player.AddScore(1));
        Assert.Equal(next.MinScore, player.TotalScore);
    }

    private static WordProgress Progress(int box, int mistakes) => new(box, DateTime.MinValue, mistakes, 0, null);
}

using DeHetWoorden.Core.Progress;

namespace DeHetWoorden.Tests;

public class WordProgressTests
{
    private static readonly DateTime Now = new(2026, 11, 27);

    [Fact]
    public void NewWord_IsDueInBoxOne()
    {
        var progress = new WordProgress();

        Assert.Equal(1, progress.Box);
        Assert.True(progress.IsDue(Now));
    }

    [Fact]
    public void CorrectAnswer_MovesUpOneBox_AndSchedulesReview()
    {
        var progress = new WordProgress();

        progress.RecordAnswer(correct: true, Now);

        Assert.Equal(2, progress.Box);
        Assert.Equal(Now.AddDays(1), progress.NextReviewAt);
        Assert.False(progress.IsDue(Now));
    }

    [Fact]
    public void Box_IsCappedAtFive()
    {
        var progress = new WordProgress();

        for (var i = 0; i < 10; i++)
        {
            progress.RecordAnswer(correct: true, Now);
        }

        Assert.Equal(WordProgress.MaxBox, progress.Box);
        Assert.True(progress.IsLearned);
        Assert.Equal(Now.AddDays(21), progress.NextReviewAt);
    }

    [Fact]
    public void WrongAnswer_SendsWordBackToBoxOne_AndCountsMistake()
    {
        var progress = new WordProgress();
        progress.RecordAnswer(correct: true, Now);
        progress.RecordAnswer(correct: true, Now);

        progress.RecordAnswer(correct: false, Now);

        Assert.Equal(1, progress.Box);
        Assert.Equal(1, progress.Mistakes);
        Assert.True(progress.WasEverMissed);
        Assert.True(progress.IsDue(Now));
    }
}

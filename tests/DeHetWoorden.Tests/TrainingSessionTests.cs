using DeHetWoorden.Core.Player;
using DeHetWoorden.Core.Training;
using DeHetWoorden.Core.Words;
using static DeHetWoorden.Tests.TestData;

namespace DeHetWoorden.Tests;

public class TrainingSessionTests
{
    private static readonly TimeSpan Slow = TimeSpan.FromSeconds(3);

    private static TrainingSession Session(PlayerState player, IEnumerable<Word> words, TrainingMode mode = TrainingMode.Quick) =>
        new(player, words.Select(w => new TrainingItem(w)).ToList(), mode);

    [Fact]
    public void FirstAnswer_GivesDailyBonus_Once()
    {
        var player = new PlayerState();
        var session = Session(player, [Het("huis"), De("deur")]);

        var first = session.Answer(Article.Het, Slow, Now);
        var second = session.Answer(Article.De, Slow, Now);

        Assert.Equal(DailyRewards.FirstSessionBonus, first.DailyBonus);
        Assert.Equal(0, second.DailyBonus);
        Assert.Equal(10 + 20 + 10, player.TotalScore);
    }

    [Fact]
    public void WrongAnswer_ResetsStreak_AndIsListedInSummary()
    {
        var player = new PlayerState();
        var session = Session(player, [Het("huis"), De("deur"), Het("boek")]);

        session.Answer(Article.Het, Slow, Now);
        var wrong = session.Answer(Article.Het, Slow, Now);
        session.Answer(Article.Het, Slow, Now);
        var summary = session.Finish(Now);

        Assert.False(wrong.Correct);
        Assert.Equal(0, wrong.Points);
        Assert.Equal(0, wrong.Streak);
        Assert.Equal("deur", Assert.Single(summary.Mistakes).Text);
        Assert.Equal(2, summary.Correct);
        Assert.Equal(1, player.ProgressFor("deur").Mistakes);
    }

    [Fact]
    public void CorrectAnswerOnRuleWord_CountsTowardsRuleStats()
    {
        var player = new PlayerState();
        var session = Session(player, [Het("meisje", rule: "-je")]);

        var result = session.Answer(Article.Het, Slow, Now);

        Assert.Equal("-je", result.Rule?.Tag);
        Assert.Equal(1, player.Stats.CorrectByRule["-je"]);
    }

    [Fact]
    public void TwentyCorrectAnswers_IsPerfectSession_AndUnlocksFoutloos()
    {
        var player = new PlayerState();
        var words = Words(20);
        var session = Session(player, words);

        foreach (var w in words)
        {
            session.Answer(w.Article, Slow, Now);
        }

        var summary = session.Finish(Now);

        Assert.True(summary.Perfect);
        Assert.Equal(1, player.Stats.PerfectSessions);
        Assert.Contains(summary.NewMedals, m => m.Achievement.Code == "foutloos" && m.Tier == 1);
    }

    [Fact]
    public void Blitz_RecordsBestCorrectCount()
    {
        var player = new PlayerState();
        var words = Words(5);
        var session = Session(player, words, TrainingMode.Blitz);

        foreach (var w in words.Take(3))
        {
            session.Answer(w.Article, Slow, Now);
        }

        var summary = session.Finish(Now);

        Assert.True(summary.NewBlitzRecord);
        Assert.False(summary.Perfect);
        Assert.Equal(3, player.Stats.BestBlitz);
    }

    [Fact]
    public void Finish_IsIdempotent()
    {
        var player = new PlayerState();
        var words = Words(20);
        var session = Session(player, words);
        foreach (var w in words)
        {
            session.Answer(w.Article, Slow, Now);
        }

        session.Finish(Now);
        session.Finish(Now);

        Assert.Equal(1, player.Stats.PerfectSessions);
    }

    [Fact]
    public void CrossingThreshold_ReportsLevelUp()
    {
        var player = new PlayerState { TotalScore = 495 };
        player.Stats.LastTrainingDay = DateOnly.FromDateTime(Now); // no daily bonus
        var session = Session(player, [Het("huis")]);

        var result = session.Answer(Article.Het, Slow, Now);

        Assert.Equal("Leerling", result.LevelUp?.Name);
    }

    [Fact]
    public void TrainingBefore8_CountsAsEarlyBird()
    {
        var player = new PlayerState();
        var session = Session(player, [Het("huis")]);

        session.Answer(Article.Het, Slow, Now.Date.AddHours(7));

        Assert.Equal(1, player.Stats.EarlyBirdSessions);
        Assert.Equal(1, player.Medals["vroegevogel"]);
    }
}

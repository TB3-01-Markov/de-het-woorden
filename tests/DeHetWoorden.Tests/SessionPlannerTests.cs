using DeHetWoorden.Core.Player;
using DeHetWoorden.Core.Training;
using static DeHetWoorden.Tests.TestData;

namespace DeHetWoorden.Tests;

public class SessionPlannerTests
{
    [Fact]
    public void Quick_TakesTwentyWords()
    {
        var items = SessionPlanner.Plan(Words(50), new PlayerState(), TrainingMode.Quick, Now, new Random(1));

        Assert.Equal(20, items.Count);
        Assert.Equal(20, items.Select(i => i.Word.Text).Distinct().Count());
    }

    [Fact]
    public void DueWordsComeBeforeNewWords_AndNotDueWordsLast()
    {
        var words = Words(30);
        var player = new PlayerState();
        player.ProgressFor(words[0].Text).RecordAnswer(false, Now.AddDays(-1)); // due (box 1)
        player.ProgressFor(words[1].Text).RecordAnswer(true, Now);              // box 2, due tomorrow

        var items = SessionPlanner.Plan(words, player, TrainingMode.Quick, Now, new Random(1), size: 30);

        Assert.Equal(words[0].Text, items[0].Word.Text);
        Assert.Equal(words[1].Text, items[^1].Word.Text);
    }

    [Fact]
    public void Topic_And_Rule_FilterWords()
    {
        var words = new[] { Het("huis", "huis"), De("deur", "huis"), Het("meisje", "familie", "-je") };

        var topic = SessionPlanner.Plan(words, new PlayerState(), TrainingMode.Topic, Now, new Random(1), "huis");
        var rule = SessionPlanner.Plan(words, new PlayerState(), TrainingMode.Rule, Now, new Random(1), "-je");

        Assert.Equal(2, topic.Count);
        Assert.Equal("meisje", Assert.Single(rule).Word.Text);
    }

    [Fact]
    public void Mistakes_OnlyMissedWordsNotYetLearned()
    {
        var words = new[] { Het("huis"), De("deur"), Het("boek") };
        var player = new PlayerState();
        player.ProgressFor("deur").RecordAnswer(false, Now);

        var items = SessionPlanner.Plan(words, player, TrainingMode.Mistakes, Now, new Random(1));

        Assert.Equal("deur", Assert.Single(items).Word.Text);
    }

    [Fact]
    public void Mistakes_IsEmptyWithoutMistakes() =>
        Assert.Empty(SessionPlanner.Plan(Words(5), new PlayerState(), TrainingMode.Mistakes, Now, new Random(1)));

    [Fact]
    public void Blitz_RepeatsWordsToFillTheQueue() =>
        Assert.Equal(200, SessionPlanner.Plan(Words(5), new PlayerState(), TrainingMode.Blitz, Now, new Random(1)).Count);

    [Fact]
    public void Sentences_HaveAPromptWithAGap()
    {
        var items = SessionPlanner.Plan(Words(5), new PlayerState(), TrainingMode.Sentences, Now, new Random(1));

        Assert.All(items, i => Assert.Contains(SentencePrompts.Gap, i.Prompt));
    }
}

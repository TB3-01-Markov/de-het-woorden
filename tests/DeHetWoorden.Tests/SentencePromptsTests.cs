using DeHetWoorden.Core.Training;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests;

public class SentencePromptsTests
{
    [Fact]
    public void UsesExampleSentence_WhenItContainsTheArticle()
    {
        var word = new Word("huis", Article.Het, "house", "Het huis is groot.");

        // Try several seeds: the example is used about half of the time.
        var prompts = Enumerable.Range(0, 20).Select(seed => SentencePrompts.Create(word, new Random(seed))).ToList();

        Assert.Contains(prompts, p => p.Prompt == "___ huis is groot.");
        Assert.All(prompts, p => Assert.Contains("___", p.Prompt));
    }

    [Theory]
    [InlineData(Article.De, "deze")]
    [InlineData(Article.Het, "dit")]
    public void Solved_FillsInTheLabelOfTheCorrectArticle(Article article, string label)
    {
        var item = new TrainingItem(new Word("x", article, "x"), "Is ___ x hier van jou?", "deze", "dit");

        Assert.Equal($"Is {label} x hier van jou?", item.Solved);
    }
}

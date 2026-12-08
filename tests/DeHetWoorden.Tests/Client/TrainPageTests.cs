using Bunit;
using DeHetWoorden.Client.Pages;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests.Client;

/// <summary>The trainer: answer, feedback, next word, keyboard. Words come from the built-in list.</summary>
public class TrainPageTests : ClientTestBase
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(3);

    [Fact]
    public void CorrectAnswer_MovesOnToTheNextWord()
    {
        var page = Render<Train>();
        var word = CurrentWord(page);

        page.Find(word.Article == Article.De ? ".answer.de" : ".answer.het").Click();

        page.WaitForAssertion(() => Assert.Equal("2 / 20", Counter(page)), Wait);
        Assert.Empty(page.FindAll(".feedback"));
    }

    [Fact]
    public void WrongAnswer_ShowsTheRightArticle_AndEnterGoesOn()
    {
        var page = Render<Train>();
        var word = CurrentWord(page);

        page.Find(word.Article == Article.De ? ".answer.het" : ".answer.de").Click();

        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".feedback")), Wait);
        Assert.Equal(word.WithArticle, page.Find(".word").TextContent.Trim()); // e.g. "het huis"
        Assert.Empty(page.FindAll(".answer")); // the feedback card replaces the buttons until Enter

        page.Find(".trainer").KeyDown(Key.Enter);

        page.WaitForAssertion(() => Assert.Equal("2 / 20", Counter(page)), Wait);
    }

    [Theory]
    [InlineData("ArrowLeft", Article.De)]
    [InlineData("ArrowRight", Article.Het)]
    public void ArrowKeys_Answer(string key, Article chosen)
    {
        var page = Render<Train>();
        var word = CurrentWord(page);

        page.Find(".trainer").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = key });

        if (word.Article == chosen)
        {
            page.WaitForAssertion(() => Assert.Equal("2 / 20", Counter(page)), Wait); // right: next word
        }
        else
        {
            page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".feedback")), Wait); // wrong: feedback
        }
    }

    private static Word CurrentWord(IRenderedComponent<Train> page)
    {
        var text = page.WaitForElement(".word").TextContent.Trim();
        return DefaultWords.All.Single(w => w.Text == text);
    }

    private static string Counter(IRenderedComponent<Train> page) => page.Find(".trainer-top .ltr").TextContent.Trim();
}

using Bunit;
using DeHetWoorden.Client.I18n;
using DeHetWoorden.Client.Pages;
using DeHetWoorden.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Client;

/// <summary>
/// The dictionary of the Theory section, on the built-in word list (the fake server has no words, so the app falls
/// back to the list it ships with: 43 words, 23 de and 20 het).
/// </summary>
public class DictionaryPageTests : ClientTestBase
{
    [Fact]
    public void ShowsEveryWord_WithItsArticle_InAlphabeticalOrder()
    {
        var page = RenderPage();

        var words = page.FindAll(".word-list li .dict-word bdi").Select(b => b.TextContent).ToList();
        Assert.Equal(43, words.Count);
        Assert.Equal(words.OrderBy(w => w.Split(' ')[1], StringComparer.OrdinalIgnoreCase), words);
        Assert.Contains("het huis", words);
        Assert.Equal("het", page.Find(".word-list li .dict-word bdi span.het").TextContent);
        Assert.Equal("43 words: 23 de, 20 het", page.Find("p[aria-live]").TextContent);
    }

    [Fact]
    public void FilteringByArticle_ShowsOnlyThoseWords()
    {
        var page = RenderPage();

        page.Find("button[data-article=het]").Click();

        Assert.Equal(20, page.FindAll(".word-list li").Count);
        Assert.All(page.FindAll(".word-list li .dict-word bdi"), w => Assert.StartsWith("het ", w.TextContent));
        Assert.Equal("20 words: 0 de, 20 het", page.Find("p[aria-live]").TextContent);
        Assert.Equal("true", page.Find("button[data-article=het]").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void FilteringByTopic_OffersToPractiseThatTopic()
    {
        var page = RenderPage();
        Assert.Empty(page.FindAll(".lesson-actions a"));

        page.Find("select").Change("eten");

        Assert.Equal(7, page.FindAll(".word-list li").Count);
        var practise = page.Find(".lesson-actions a.primary");
        Assert.Equal("train/topic?filter=eten", practise.GetAttribute("href"));
        Assert.Equal("Practise Eten", practise.TextContent);
    }

    [Theory]
    [InlineData("stoel")]
    [InlineData("de stoel")]
    [InlineData("STOEL")]
    [InlineData("chair")] // the English translation
    public void Search_FindsAWord_ByItsDutch_OrByItsTranslation(string query)
    {
        var page = RenderPage();

        page.Find("input[type=search]").Input(query);

        Assert.Equal("de stoel", Assert.Single(page.FindAll(".word-list li .dict-word bdi")).TextContent);
    }

    [Fact]
    public void Search_UsesTheTranslationInTheInterfaceLanguage()
    {
        SetLanguage("ru");
        var page = RenderPage();

        page.Find("input[type=search]").Input("стул");

        var word = Assert.Single(page.FindAll(".word-list li"));
        Assert.Contains("— стул", word.TextContent);
    }

    [Fact]
    public void NothingFound_SaysSo()
    {
        var page = RenderPage();

        page.Find("input[type=search]").Input("xyz");

        Assert.Empty(page.FindAll(".word-list li"));
        Assert.Equal("Nothing found", page.Find(".words-none").TextContent);
    }

    [Fact]
    public void EveryWord_ShowsThePlayersOwnProgress_AndMistakesCanBePractised()
    {
        var state = Services.GetRequiredService<PlayerStore>().State;
        var now = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 5; i++) state.ProgressFor("stoel").RecordAnswer(true, now); // box 5: learned
        state.ProgressFor("huis").RecordAnswer(false, now); // missed, not learned
        state.ProgressFor("boek").RecordAnswer(true, now); // seen, no mistakes, not learned yet

        var page = RenderPage();

        Assert.Equal("learned", StatusOf(page, "stoel"));
        Assert.Equal("had mistakes", StatusOf(page, "huis"));
        Assert.Equal("learning", StatusOf(page, "boek"));
        Assert.Equal("not seen yet", StatusOf(page, "kaas"));
        Assert.Equal("train/mistakes", page.Find(".lesson-actions a").GetAttribute("href"));
    }

    [Fact]
    public void InDutch_ThereAreNoTranslations()
    {
        SetLanguage("nl");

        var page = RenderPage();

        Assert.Equal("Woordenlijst", page.Find("h1").TextContent);
        Assert.DoesNotContain(page.FindAll(".word-list li"), li => li.TextContent.Contains(" — "));
    }

    [Fact]
    public void SwitchingTheLanguage_UpdatesTheTranslations_WithoutReload()
    {
        var page = RenderPage();
        Assert.Contains(page.FindAll(".word-list li"), li => li.TextContent.Contains("— chair"));

        SetLanguage("ru");

        page.WaitForAssertion(() => Assert.Contains(page.FindAll(".word-list li"), li => li.TextContent.Contains("— стул")));
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier.Contains("reload"));
    }

    [Fact]
    public void LinksBackToTheLastLesson()
    {
        var page = RenderPage();

        Assert.Equal("theory/grammar", page.Find(".lesson-nav a[rel=prev]").GetAttribute("href"));
        Assert.Equal("theory", page.Find("a.muted").GetAttribute("href"));
    }

    private IRenderedComponent<Dictionary> RenderPage()
    {
        var page = Render<Dictionary>();
        page.WaitForElement(".word-list, p");
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".word-filters")));
        return page;
    }

    private static string StatusOf(IRenderedComponent<Dictionary> page, string word) =>
        page.FindAll(".word-list li").Single(li => li.QuerySelector(".dict-word bdi")!.TextContent.EndsWith(" " + word, StringComparison.Ordinal))
            .QuerySelector(".word-status")!.TextContent;

    private void SetLanguage(string code) =>
        Services.GetRequiredService<Loc>().SetLanguageAsync(code).GetAwaiter().GetResult();
}

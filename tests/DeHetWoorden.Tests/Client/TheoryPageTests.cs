using Bunit;
using DeHetWoorden.Client.I18n;
using Microsoft.Extensions.DependencyInjection;
using HomePage = DeHetWoorden.Client.Pages.Index;
using TheoryPage = DeHetWoorden.Client.Pages.Theory;

namespace DeHetWoorden.Tests.Client;

/// <summary>The Theory section: the home tiles, the lesson pages in several languages, links and navigation.</summary>
public class TheoryPageTests : ClientTestBase
{
    [Fact]
    public void Home_HasTheTheorySection_BelowPlayingWithOthers()
    {
        var home = Render<HomePage>();

        var headings = home.FindAll("section h2").Select(h => h.TextContent).ToList();
        Assert.Equal(["More ways to practise", "Play with others", "Theory"], headings.TakeLast(3));
        var tiles = home.FindAll("section:last-of-type a.tile").Select(a => a.GetAttribute("href")).ToList();
        Assert.Equal(["theory/basics", "theory/grammar", "theory/words"], tiles);
        home.WaitForAssertion(() => Assert.Equal("43 words", home.Find("a.tile[href='theory/words'] span").TextContent));
    }

    [Fact]
    public void Hub_ListsTheLessons_AndAnUnknownLessonShowsTheHub()
    {
        var hub = Render<TheoryPage>();
        Assert.Equal("Theory", hub.Find("h1").TextContent);
        Assert.Equal(3, hub.FindAll("a.tile").Count);

        var unknown = Render<TheoryPage>(p => p.Add(c => c.Slug, "nope"));
        Assert.Equal("Theory", unknown.Find("h1").TextContent);
    }

    [Fact]
    public void Lesson_InRussian_ShowsRussianTexts_DutchLeftToRight_AndColouredArticles()
    {
        SetLanguage("ru");

        var page = Render<TheoryPage>(p => p.Add(c => c.Slug, "basics"));

        Assert.Equal("Что такое de и het", page.Find("h1").TextContent);
        Assert.Contains("Два рода", page.FindAll("h2").Select(h => h.TextContent));
        var dutch = page.FindAll("bdi.nl");
        Assert.NotEmpty(dutch);
        Assert.All(dutch, d => Assert.Equal("ltr", d.GetAttribute("dir")));
        Assert.Contains(page.FindAll(".examples .example"), e => e.TextContent.Contains("de stoel") && e.TextContent.Contains("— стул"));
        Assert.Contains(page.FindAll("bdi.nl span.het"), s => s.TextContent == "het");
    }

    [Fact]
    public void Lesson_InDutch_HasNoTranslations()
    {
        SetLanguage("nl");

        var page = Render<TheoryPage>(p => p.Add(c => c.Slug, "basics"));

        Assert.Equal("Wat zijn de en het?", page.Find("h1").TextContent);
        Assert.Contains(page.FindAll(".examples .example"), e => e.TextContent.Contains("de stoel"));
        Assert.DoesNotContain(page.FindAll(".examples .example"), e => e.TextContent.Contains(" — "));
    }

    [Fact]
    public void Lesson_InArabic_KeepsTheDutchLeftToRight()
    {
        SetLanguage("ar");

        var page = Render<TheoryPage>(p => p.Add(c => c.Slug, "grammar"));

        Assert.Contains("أداة التعريف", page.Find("h1").TextContent);
        Assert.All(page.FindAll(".compare td bdi"), d => Assert.Equal("ltr", d.GetAttribute("dir")));
        Assert.StartsWith("→", page.Find(".lesson-nav a[rel=prev]").TextContent); // "back" points right in Arabic
    }

    [Fact]
    public void SwitchingTheLanguage_RerendersTheOpenLesson_WithoutReload()
    {
        var page = Render<TheoryPage>(p => p.Add(c => c.Slug, "grammar"));
        Assert.Equal("What the article changes", page.Find("h1").TextContent);

        SetLanguage("ru");

        page.WaitForAssertion(() => Assert.Equal("На что влияет артикль", page.Find("h1").TextContent));
        Assert.Equal("de-слово", page.Find(".compare th.de").TextContent);
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier.Contains("reload"));
    }

    [Fact]
    public void Lessons_LinkToRuleCards_Training_AndEachOther()
    {
        var basics = Render<TheoryPage>(p => p.Add(c => c.Slug, "basics"));

        Assert.Contains(basics.FindAll(".rule-links a"), a => a.GetAttribute("href") == "rules/-heid" && a.TextContent == "Words ending in -heid");
        Assert.Equal(["train/quick", "rules"], basics.FindAll(".lesson-actions a").Select(a => a.GetAttribute("href")));
        Assert.Empty(basics.FindAll(".lesson-nav a[rel=prev]"));
        Assert.Equal("theory/grammar", basics.Find(".lesson-nav a[rel=next]").GetAttribute("href"));

        var grammar = Render<TheoryPage>(p => p.Add(c => c.Slug, "grammar"));

        Assert.Equal("train/sentences", grammar.Find(".lesson-actions a").GetAttribute("href"));
        Assert.Equal("Practise In a sentence", grammar.Find(".lesson-actions a").TextContent);
        Assert.Equal("theory/basics", grammar.Find(".lesson-nav a[rel=prev]").GetAttribute("href"));
        Assert.Equal("theory/words", grammar.Find(".lesson-nav a[rel=next]").GetAttribute("href"));
        Assert.Equal(10, grammar.FindAll(".compare tbody tr").Count);
    }

    private void SetLanguage(string code) =>
        Services.GetRequiredService<Loc>().SetLanguageAsync(code).GetAwaiter().GetResult();
}

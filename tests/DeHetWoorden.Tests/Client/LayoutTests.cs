using System.Globalization;
using Bunit;
using DeHetWoorden.Client.Layout;
using DeHetWoorden.Client.Pages;
using DeHetWoorden.Client.Services;
using Microsoft.AspNetCore.Components;

namespace DeHetWoorden.Tests.Client;

public class LayoutTests : ClientTestBase
{
    [Fact]
    public void EveryPage_HasTheAuthorLine_WithALinkToAbout()
    {
        var layout = Render<MainLayout>(p => p.Add(c => c.Body, (RenderFragment)(b => b.AddContent(0, "page"))));

        var footer = layout.Find("footer.site-footer");
        Assert.Contains("© 2026", footer.TextContent);
        Assert.Contains("Kostiantyn Markov", footer.TextContent);
        Assert.Equal("about", footer.QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    public void SwitchingTheLanguage_ChangesTheTexts_WithoutReloadingThePage()
    {
        var layout = Render<MainLayout>(p => p.Add(c => c.Body, (RenderFragment)(b => b.AddContent(0, "page"))));
        Assert.Contains("Train", layout.Find("nav.nav").TextContent);

        layout.Find(".lang-button").Click();
        layout.FindAll(".lang-list button").Single(b => b.TextContent.Contains("Русский")).Click();

        layout.WaitForAssertion(() => Assert.Contains("Тренировка", layout.Find("nav.nav").TextContent));
        Assert.Contains("О приложении", layout.Find("footer.site-footer").TextContent);
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier.Contains("reload"));
    }

    [Fact]
    public void AboutPage_ShowsTheAuthor_AndOpensLinkedInInANewTab()
    {
        var page = Render<About>();

        Assert.Equal("Kostiantyn Markov", page.Find(".about-name").TextContent.Trim());
        var link = page.Find("a[href*='linkedin.com']");
        Assert.Equal("_blank", link.GetAttribute("target"));
        Assert.Equal("noopener noreferrer", link.GetAttribute("rel"));
        // Release builds (CI, hosting) carry the build date, local Debug builds do not.
        var updated = page.FindAll("p.small.muted");
        if (BuildInfo.Date is { } date)
        {
            Assert.Contains(date.ToString("d", CultureInfo.CurrentCulture), Assert.Single(updated).TextContent);
        }
        else
        {
            Assert.Empty(updated);
        }
    }
}

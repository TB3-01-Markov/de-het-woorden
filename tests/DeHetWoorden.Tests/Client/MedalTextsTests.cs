using Bunit;
using DeHetWoorden.Client.Components;
using DeHetWoorden.Client.I18n;
using DeHetWoorden.Core.Achievements;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Client;

/// <summary>Medal texts come from the interface language, not from English text in Core.</summary>
public class MedalTextsTests : ClientTestBase
{
    [Fact]
    public void MedalDescription_UsesTheTierThreshold()
    {
        var loc = Services.GetRequiredService<Loc>();

        Assert.Equal("A streak of 50 correct answers in a row", loc.MedalDescription(Medals.Find("vuurvogel")!, 1));
        Assert.Equal("A streak of 100 correct answers in a row", loc.MedalDescription(Medals.Find("vuurvogel")!, 2));
    }

    [Fact]
    public async Task MedalIcon_IsLabelledInTheInterfaceLanguage()
    {
        await Services.GetRequiredService<Loc>().SetLanguageAsync("ru");
        var medal = Medals.Find("vuurvogel")!;

        var bronze = Render<MedalIcon>(p => p.Add(m => m.Achievement, medal).Add(m => m.Tier, 1));
        var locked = Render<MedalIcon>(p => p.Add(m => m.Achievement, medal).Add(m => m.Tier, 0));
        var hidden = Render<MedalIcon>(p => p.Add(m => m.Achievement, Medals.Find("vroegevogel")!).Add(m => m.Hidden, true));

        Assert.Equal("Vuurvogel, Бронза", bronze.Find("svg").GetAttribute("aria-label"));
        Assert.Equal("Vuurvogel", locked.Find("svg").GetAttribute("aria-label"));
        Assert.Equal("Скрытая медаль", hidden.Find("svg").GetAttribute("aria-label")); // the name stays a secret
    }
}

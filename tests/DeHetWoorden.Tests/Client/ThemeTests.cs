using Bunit;
using DeHetWoorden.Client.Components;
using DeHetWoorden.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Client;

/// <summary>
/// The theme part of the language menu. Saving and applying happen in the browser (dhw.setTheme writes dhw.theme
/// and sets data-theme on the page); here we check that choosing calls it at once and what the menu shows.
/// </summary>
public class ThemeTests : ClientTestBase
{
    [Fact]
    public void ChoosingATheme_SavesAndAppliesIt_AtOnce_AndKeepsTheMenuOpen()
    {
        var picker = Render<LanguagePicker>();
        picker.Find(".lang-button").Click();

        picker.Find("[data-theme-code=dark]").Click();

        var call = Assert.Single(JSInterop.Invocations, i => i.Identifier == "dhw.setTheme");
        Assert.Equal("dark", call.Arguments.Single());
        Assert.Equal("dark", Services.GetRequiredService<ThemeService>().Current);
        Assert.Equal("true", picker.Find("[data-theme-code=dark]").GetAttribute("aria-checked"));
        Assert.Equal("false", picker.Find("[data-theme-code=system]").GetAttribute("aria-checked"));
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier.Contains("reload"));
    }

    [Fact]
    public void NothingSaved_MeansAsOnTheDevice()
    {
        var picker = Render<LanguagePicker>();
        picker.Find(".lang-button").Click();

        Assert.Equal(ThemeService.System, Services.GetRequiredService<ThemeService>().Current);
        Assert.Equal("true", picker.Find("[data-theme-code=system]").GetAttribute("aria-checked"));
        Assert.Contains("As on the device", picker.Find(".lang-button").GetAttribute("aria-label"));
    }

    [Fact]
    public async Task ASavedTheme_IsShownAsChosen()
    {
        JSInterop.Setup<string?>("dhw.get", "dhw.theme").SetResult("sepia");
        await Services.GetRequiredService<ThemeService>().LoadAsync();

        var picker = Render<LanguagePicker>();
        picker.Find(".lang-button").Click();

        Assert.Equal("true", picker.Find("[data-theme-code=sepia]").GetAttribute("aria-checked"));
    }

    [Theory]
    [InlineData("neon")]   // a theme this version does not know (removed, or from a newer version)
    [InlineData("")]
    [InlineData("DARK")]
    public async Task AnUnknownSavedValue_MeansAsOnTheDevice(string saved)
    {
        JSInterop.Setup<string?>("dhw.get", "dhw.theme").SetResult(saved);
        var theme = Services.GetRequiredService<ThemeService>();

        await theme.LoadAsync();

        Assert.Equal(ThemeService.System, theme.Current);
    }

    [Fact]
    public async Task SettingAnUnknownTheme_AppliesAsOnTheDevice()
    {
        var theme = Services.GetRequiredService<ThemeService>();

        await theme.SetAsync("neon");

        Assert.Equal(ThemeService.System, theme.Current);
        Assert.Equal("system", Assert.Single(JSInterop.Invocations, i => i.Identifier == "dhw.setTheme").Arguments.Single());
    }

    [Fact]
    public void ChoosingALanguage_StillClosesTheMenu()
    {
        var picker = Render<LanguagePicker>();
        picker.Find(".lang-button").Click();

        picker.FindAll(".lang-list button").Single(b => b.TextContent.Contains("Nederlands")).Click();

        picker.WaitForAssertion(() => Assert.Empty(picker.FindAll(".lang-menu")));
    }
}

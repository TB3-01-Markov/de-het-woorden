using Bunit;
using DeHetWoorden.Client.Components;
using DeHetWoorden.Client.Layout;
using DeHetWoorden.Client.Services;
using Microsoft.AspNetCore.Components;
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
        Assert.Contains("Language and theme: English, As on the device", picker.Find(".lang-button .with-themes").TextContent);
        Assert.Equal("Language: English", picker.Find(".lang-button .without-themes").TextContent);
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
    public void TheThemeButton_OpensTheThemes_AndShowsTheChosenOne()
    {
        var picker = Render<ThemePicker>();
        Assert.Equal("Theme: As on the device", picker.Find(".theme-button .visually-hidden").TextContent);

        picker.Find(".theme-button").Click();
        picker.Find("[data-theme-code=contrast]").Click();

        Assert.Equal("contrast", Assert.Single(JSInterop.Invocations, i => i.Identifier == "dhw.setTheme").Arguments.Single());
        Assert.Equal(6, picker.FindAll(".theme-menu [role=radio]").Count);
        Assert.Equal("true", picker.Find("[data-theme-code=contrast]").GetAttribute("aria-checked"));
        Assert.Contains("🔲", picker.Find(".theme-button").TextContent);
        Assert.Equal("Theme: High contrast", picker.Find(".theme-button .visually-hidden").TextContent);
    }

    [Fact]
    public void TheHeader_HasBoth_AndTheyAgree()
    {
        // Which of the two is visible depends on the screen width (CSS); both show the same choice.
        var layout = Render<MainLayout>(p => p.Add(c => c.Body, (RenderFragment)(b => b.AddContent(0, "page"))));
        layout.Find(".theme-button").Click();
        layout.Find(".theme-menu [data-theme-code=sepia]").Click();

        layout.Find(".lang-button").Click();

        layout.WaitForAssertion(() => Assert.Equal("true", layout.Find(".lang-menu [data-theme-code=sepia]").GetAttribute("aria-checked")));
        Assert.Contains("Sepia", layout.Find(".lang-button .with-themes").TextContent);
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

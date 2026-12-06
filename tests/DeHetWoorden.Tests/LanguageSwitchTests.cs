using System.Globalization;
using System.Runtime.CompilerServices;
using DeHetWoorden.Client.I18n;
using Microsoft.JSInterop;

namespace DeHetWoorden.Tests;

[CollectionDefinition(nameof(CultureChangingTests), DisableParallelization = true)]
public sealed class CultureChangingTests;

/// <summary>Switching the language re-renders components in place instead of reloading the page.</summary>
[Collection(nameof(CultureChangingTests))]
public sealed class LanguageSwitchTests : IDisposable
{
    private readonly CultureInfo _culture = CultureInfo.DefaultThreadCurrentCulture ?? CultureInfo.CurrentCulture;
    private readonly CultureInfo _uiCulture = CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.CurrentUICulture;
    private readonly FakeJs _js = new();

    [Fact]
    public async Task Switching_ChangesTextsAndCulture_AndNotifiesComponents_WithoutReload()
    {
        var loc = await CreateAsync("en");
        var component = new Listener();
        loc.Track(component);

        await loc.SetLanguageAsync("nl");

        Assert.Equal(1, component.Calls);
        Assert.Equal("nl", loc.Language);
        Assert.Equal("Oefenen", loc["nav.train"]);
        Assert.Equal("nl-BE", CultureInfo.DefaultThreadCurrentCulture?.Name);
        Assert.Contains(("dhw.set", "dhw.lang,nl"), _js.Calls);
        Assert.Contains(("dhw.setHtmlLang", "nl,ltr"), _js.Calls);
        Assert.DoesNotContain(_js.Calls, c => c.Identifier.Contains("reload"));
    }

    [Fact]
    public async Task Arabic_TurnsThePageRightToLeft_AndBack()
    {
        var loc = await CreateAsync("en");

        await loc.SetLanguageAsync("ar");
        await loc.SetLanguageAsync("zh");

        Assert.Equal(["ar,rtl", "zh,ltr"], _js.Calls.Where(c => c.Identifier == "dhw.setHtmlLang").Select(c => c.Argument).Skip(1));
        Assert.Equal("练习", loc["nav.train"]);
    }

    [Fact]
    public async Task ChoosingTheCurrentLanguage_DoesNothing()
    {
        var loc = await CreateAsync("ru");
        var component = new Listener();
        loc.Track(component);
        _js.Calls.Clear();

        await loc.SetLanguageAsync("ru");

        Assert.Equal(0, component.Calls);
        Assert.Empty(_js.Calls);
    }

    [Fact]
    public async Task ClosedPages_AreNotKeptAlive()
    {
        var loc = await CreateAsync("en");
        var closed = TrackTemporaryListener(loc);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(closed.TryGetTarget(out _));
        await loc.SetLanguageAsync("fr"); // a collected listener is simply skipped
    }

    public void Dispose()
    {
        CultureInfo.DefaultThreadCurrentCulture = _culture;
        CultureInfo.DefaultThreadCurrentUICulture = _uiCulture;
    }

    private async Task<Loc> CreateAsync(string language)
    {
        _js.Saved = language;
        var loc = new Loc(_js);
        await loc.InitializeAsync();
        return loc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<Listener> TrackTemporaryListener(Loc loc)
    {
        var listener = new Listener();
        loc.Track(listener);
        return new WeakReference<Listener>(listener);
    }

    private sealed class Listener : ILanguageAware
    {
        public int Calls { get; private set; }
        public void LanguageChanged() => Calls++;
    }

    /// <summary>Answers the few JS calls Loc makes and records them.</summary>
    private sealed class FakeJs : IJSRuntime
    {
        public string? Saved { get; set; }
        public List<(string Identifier, string? Argument)> Calls { get; } = [];

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            var argument = args is { Length: > 0 } ? string.Join(",", args) : null;
            object? result = identifier switch
            {
                "dhw.get" => Saved,
                "dhw.browserLanguage" => "en-GB",
                "dhw.set" => true,
                _ => null,
            };
            if (identifier is not ("dhw.get" or "dhw.browserLanguage")) Calls.Add((identifier, argument));
            return ValueTask.FromResult((TValue)result!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);
    }
}

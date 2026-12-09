using Microsoft.JSInterop;

namespace DeHetWoorden.Client.Services;

/// <summary>A colour theme the player can choose; its name is the text "theme." + Code.</summary>
public sealed record ThemeOption(string Code, string Icon);

/// <summary>
/// The colour theme of this device, saved in dhw.theme and not synced with the account: a phone can be dark
/// while the laptop is light. "system" follows the device's light or dark mode. index.html applies the saved
/// theme before the page draws; this service shows and changes the choice.
/// A new theme needs: its block in app.css, its browser bar colour in index.html, a line here and its name
/// ("theme." + code) in Texts.cs.
/// </summary>
public sealed class ThemeService(IJSRuntime js)
{
    public const string System = "system";

    public static readonly IReadOnlyList<ThemeOption> All =
    [
        new(System, "🖥️"),
        new("light", "☀️"),
        new("strong", "🔆"),
        new("dark", "🌙"),
        new("contrast", "🔲"),
        new("sepia", "📜"),
    ];

    public string Current { get; private set; } = System;

    /// <summary>The theme changed: the theme button and both theme lists show the new choice.</summary>
    public event Action? Changed;

    public async Task LoadAsync() => Current = Normalize(await js.InvokeAsync<string?>("dhw.get", "dhw.theme"));

    public async Task SetAsync(string theme)
    {
        Current = Normalize(theme);
        await js.InvokeVoidAsync("dhw.setTheme", Current);
        Changed?.Invoke();
    }

    /// <summary>A known theme, or "system" for nothing saved or a value this version does not know.</summary>
    public static string Normalize(string? theme) => All.Any(t => t.Code == theme) ? theme! : System;
}

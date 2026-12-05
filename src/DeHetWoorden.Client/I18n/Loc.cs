using System.Globalization;
using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.JSInterop;

namespace DeHetWoorden.Client.I18n;

/// <param name="Code">ISO 639-1 language code, used internally (uk = Ukrainian).</param>
/// <param name="Label">Short label shown in the picker (UA for Ukrainian, so it is not read as "United Kingdom").</param>
/// <param name="Flag">Flag drawn next to the label.</param>
public sealed record LanguageOption(string Code, string Label, string Name, string Culture, string Flag);

/// <summary>
/// Interface language: texts from <see cref="Texts"/>, plural forms and the .NET culture (dates, numbers).
/// Changing the language reloads the page, so every component simply renders in the new language.
/// </summary>
public sealed class Loc(IJSRuntime js)
{
    private const string Key = "dhw.lang";

    public static readonly IReadOnlyList<LanguageOption> Languages =
    [
        new("en", "EN", "English", "en-GB", "gb"),
        new("nl", "NL", "Nederlands", "nl-BE", "nl"),
        new("fr", "FR", "Français", "fr-BE", "fr"),
        new("ru", "RU", "Русский", "ru-RU", "ru"),
        new("uk", "UA", "Українська", "uk-UA", "ua"),
    ];

    private int _index;

    public string Language => Languages[_index].Code;

    public LanguageOption Current => Languages[_index];

    /// <summary>Reads the saved language (or the browser's) and applies its culture. Call once at startup.</summary>
    public async Task InitializeAsync()
    {
        var saved = await js.InvokeAsync<string?>("dhw.get", Key);
        var browser = await js.InvokeAsync<string>("dhw.browserLanguage");
        var code = Languages.Any(l => l.Code == saved) ? saved! : browser.Split('-')[0].ToLowerInvariant();
        _index = Math.Max(0, Languages.ToList().FindIndex(l => l.Code == code));

        var culture = new CultureInfo(Languages[_index].Culture);
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        await js.InvokeVoidAsync("dhw.setHtmlLang", Language);
    }

    public async Task SetLanguageAsync(string code)
    {
        await js.InvokeAsync<bool>("dhw.set", Key, code);
        await js.InvokeVoidAsync("location.reload");
    }

    /// <summary>A text, formatted with <paramref name="args"/>. Unknown keys are shown as the key itself.</summary>
    public string this[string key, params object?[] args] => Format(Raw(key), args);

    /// <summary>
    /// A text with plural forms separated by "|": one|other (en, nl, fr) or one|few|many (ru, uk).
    /// {0} is the number.
    /// </summary>
    public string Plural(string key, int n, params object?[] extra)
    {
        var forms = Raw(key).Split('|');
        var form = forms[Math.Min(PluralIndex(Language, n), forms.Length - 1)];
        return Format(form, [n, .. extra]);
    }

    public static int PluralIndex(string language, int n)
    {
        var abs = Math.Abs(n);
        switch (language)
        {
            case "ru":
            case "uk":
                if (abs % 10 == 1 && abs % 100 != 11) return 0;
                if (abs % 10 is >= 2 and <= 4 && abs % 100 is < 12 or > 14) return 1;
                return 2;
            case "fr":
                return abs <= 1 ? 0 : 1;
            default:
                return abs == 1 ? 0 : 1;
        }
    }

    /// <summary>
    /// Text for an API error: translated by its code when the client knows the code,
    /// otherwise the English text from the server (e.g. detailed admin validation messages).
    /// </summary>
    public string? Error(ApiError? error) =>
        error is null ? null : Texts.All.ContainsKey("err." + error.Code) ? this["err." + error.Code] : error.Error;

    /// <summary>Text for an error code alone (SignalR hub errors carry only the code).</summary>
    public string ErrorCode(string code) =>
        Texts.All.ContainsKey("err." + code) ? this["err." + code] : ErrorCodes.Describe(code);

    public string? Translation(Word word) => word.TranslationFor(Language);

    public string RuleTitle(RuleInfo rule) => Texts.All.ContainsKey($"rule.{rule.Tag}.title") ? this[$"rule.{rule.Tag}.title"] : rule.Title;
    public string RuleText(RuleInfo rule) => Texts.All.ContainsKey($"rule.{rule.Tag}.text") ? this[$"rule.{rule.Tag}.text"] : rule.Explanation;

    /// <summary>The condition of a medal tier (0 = bronze, 1 = silver, 2 = gold).</summary>
    public string MedalDescription(Achievement achievement, int tierIndex) =>
        Plural("medal." + achievement.Code, achievement.Thresholds[Math.Clamp(tierIndex, 0, achievement.Thresholds.Length - 1)]);

    public string TierName(int tier) => tier is >= 1 and <= 3 ? this["tier." + tier] : "";

    private string Raw(string key) => Texts.All.TryGetValue(key, out var values) ? values[_index] : key;

    private static string Format(string text, object?[] args) =>
        args.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, args);
}

using System.Globalization;
using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Training;
using DeHetWoorden.Core.Words;
using Microsoft.JSInterop;

namespace DeHetWoorden.Client.I18n;

/// <param name="Code">ISO 639-1 language code, used internally (uk = Ukrainian).</param>
/// <param name="Label">Short label shown in the picker (UA for Ukrainian, so it is not read as "United Kingdom").</param>
/// <param name="Flag">Flag drawn next to the label.</param>
/// <param name="RightToLeft">Written right to left (Arabic): the page layout is mirrored.</param>
public sealed record LanguageOption(string Code, string Label, string Name, string Culture, string Flag, bool RightToLeft = false);

/// <summary>
/// Interface language: texts from <see cref="Texts"/>, plural forms and the .NET culture (dates, numbers).
/// Changing the language re-renders the tracked components in place (see <see cref="LocalizedComponentBase"/>);
/// all culture data is loaded (BlazorWebAssemblyLoadAllGlobalizationData), so no page reload is needed.
/// </summary>
public sealed class Loc(IJSRuntime js)
{
    private const string Key = "dhw.lang";

    public static readonly IReadOnlyList<LanguageOption> Languages =
    [
        new("en", "EN", "English", "en-GB", "gb"),
        new("nl", "NL", "Nederlands", "nl-BE", "nl"),
        new("fr", "FR", "Français", "fr-BE", "fr"),
        new("de", "DE", "Deutsch", "de-BE", "de"),
        new("es", "ES", "Español", "es-ES", "es"),
        new("ru", "RU", "Русский", "ru-RU", "ru"),
        new("uk", "UA", "Українська", "uk-UA", "ua"),
        new("ar", "AR", "العربية", "ar-EG", "ar", RightToLeft: true), // ar-EG: Gregorian calendar (ar-SA would show Hijri dates)
        new("zh", "ZH", "中文", "zh-CN", "cn"),
    ];

    private int _index;

    // Weak, so a page that was closed is not kept alive by the language service.
    private readonly List<WeakReference<ILanguageAware>> _listeners = [];
    private int _pruneAt = 64;

    public string Language => Languages[_index].Code;

    public LanguageOption Current => Languages[_index];

    /// <summary>Reads the saved language (or the browser's) and applies its culture. Call once at startup.</summary>
    public async Task InitializeAsync()
    {
        var saved = await js.InvokeAsync<string?>("dhw.get", Key);
        var browser = await js.InvokeAsync<string>("dhw.browserLanguage");
        var code = Languages.Any(l => l.Code == saved) ? saved! : browser.Split('-')[0].ToLowerInvariant();
        _index = Math.Max(0, IndexOf(code));
        ApplyCulture();
        await js.InvokeVoidAsync("dhw.setHtmlLang", Language, Current.RightToLeft ? "rtl" : "ltr");
    }

    /// <summary>Switches the language, saves the choice and re-renders every tracked component.</summary>
    public async Task SetLanguageAsync(string code)
    {
        var index = IndexOf(code);
        if (index < 0 || index == _index) return;

        _index = index;
        ApplyCulture();
        await js.InvokeAsync<bool>("dhw.set", Key, code);
        await js.InvokeVoidAsync("dhw.setHtmlLang", Language, Current.RightToLeft ? "rtl" : "ltr");

        foreach (var weak in _listeners.ToList())
        {
            if (weak.TryGetTarget(out var listener)) listener.LanguageChanged();
        }
    }

    /// <summary>Registers a component to re-render when the language changes.</summary>
    public void Track(ILanguageAware listener)
    {
        if (_listeners.Count >= _pruneAt)
        {
            _listeners.RemoveAll(w => !w.TryGetTarget(out _));
            _pruneAt = Math.Max(64, _listeners.Count * 2);
        }

        _listeners.Add(new WeakReference<ILanguageAware>(listener));
    }

    private static int IndexOf(string code) => Languages.ToList().FindIndex(l => l.Code == code);

    /// <summary>Dates and numbers follow the language (e.g. "1,3 s" in Dutch).</summary>
    private void ApplyCulture()
    {
        var culture = new CultureInfo(Languages[_index].Culture);
        // The defaults are what renders see; CurrentCulture only lasts for the current async flow.
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    /// <summary>A text, formatted with <paramref name="args"/>. Unknown keys are shown as the key itself.</summary>
    public string this[string key, params object?[] args] => Format(Raw(key), args);

    /// <summary>
    /// A text with plural forms separated by "|" (CLDR plural categories): one|other (en, nl, fr, de, es),
    /// one|few|many (ru, uk), zero|one|two|few|many|other (ar), a single form (zh). {0} is the number.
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
            case "ar":
                if (abs == 0) return 0;
                if (abs == 1) return 1;
                if (abs == 2) return 2;
                if (abs % 100 is >= 3 and <= 10) return 3;
                if (abs % 100 is >= 11 and <= 99) return 4;
                return 5;
            case "zh":
                return 0;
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
        error is null ? null : Texts.All.ContainsKey("err." + error.Code) ? ErrorText(error.Code) : error.Error;

    /// <summary>Text for an error code alone (SignalR hub errors carry only the code).</summary>
    public string ErrorCode(string code) =>
        Texts.All.ContainsKey("err." + code) ? ErrorText(code) : ErrorCodes.Describe(code);

    // Error texts with a number from the rules: the number comes from the constant, not from the text.
    private string ErrorText(string code) => code switch
    {
        ErrorCodes.NicknameLength => Plural("err." + code, Nicknames.MaxLength, Nicknames.MinLength),
        ErrorCodes.GameFull => Plural("err." + code, LiveGame.MaxPlayers),
        _ => this["err." + code],
    };

    public string? Translation(Word word) => word.TranslationFor(Language);

    /// <summary>Day, date and time in the order of the current language ("Mon 7 December 21:19", "周一 12月7日 21:19").</summary>
    public static string FormatDateTime(DateTime value)
    {
        var format = CultureInfo.CurrentCulture.DateTimeFormat;
        return $"{value.ToString("ddd", format)} {value.ToString(format.MonthDayPattern, format)} {value.ToString("t", format)}";
    }

    public string RuleTitle(RuleInfo rule) => Texts.All.ContainsKey($"rule.{rule.Tag}.title") ? this[$"rule.{rule.Tag}.title"] : rule.Title;
    public string RuleText(RuleInfo rule) => Texts.All.ContainsKey($"rule.{rule.Tag}.text") ? this[$"rule.{rule.Tag}.text"] : rule.Explanation;

    /// <summary>The condition of a medal tier (0 = bronze, 1 = silver, 2 = gold).</summary>
    public string MedalDescription(Achievement achievement, int tierIndex) =>
        Plural("medal." + achievement.Code, achievement.Thresholds[Math.Clamp(tierIndex, 0, achievement.Thresholds.Length - 1)],
            MedalRuleNumbers(achievement.Code));

    /// <summary>"in 60 seconds": how long a blitz round lasts, in the form the language needs.</summary>
    public string BlitzTime => Plural("train.blitzTime", SessionPlanner.BlitzSeconds);

    // Some medal texts name a game rule ({1}): it comes from the constant, so the text follows the rule.
    private object?[] MedalRuleNumbers(string code) => code switch
    {
        "foutloos" => [Plural("train.sessionWords", SessionPlanner.DefaultSessionSize)],
        "bliksem" => [BlitzTime],
        "vroegevogel" => [TrainingSession.EarlyBirdHour],
        _ => [],
    };

    public string TierName(int tier) => tier is >= 1 and <= 3 ? this["tier." + tier] : "";

    private string Raw(string key) => Texts.All.TryGetValue(key, out var text) ? text.For(Language) : key;

    private static string Format(string text, object?[] args) =>
        args.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, args);
}

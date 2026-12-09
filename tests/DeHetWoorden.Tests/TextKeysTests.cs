using System.Text.RegularExpressions;
using DeHetWoorden.Client.I18n;
using DeHetWoorden.Client.Services;
using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests;

/// <summary>
/// Safety net for the interface texts: a key used in the code must exist, every text must be used,
/// and every language column must hold text in its own script (catches swapped columns).
/// </summary>
public partial class TextKeysTests
{
    private static readonly string[] Columns = Loc.Languages.Select(l => l.Code).ToArray();

    [Fact]
    public void EveryKeyUsedInTheCode_HasATranslation()
    {
        var missing = KeysUsedInCode().Where(k => !Texts.All.ContainsKey(k)).Order().ToList();

        Assert.True(missing.Count == 0, "Used in the code but missing in Texts: " + string.Join(", ", missing));
    }

    [Fact]
    public void EveryText_IsUsed()
    {
        var used = KeysUsedInCode().Concat(KeysBuiltAtRunTime()).ToHashSet();

        var unused = Texts.All.Keys.Where(k => !used.Contains(k)).Order().ToList();

        Assert.True(unused.Count == 0, "In Texts but never used: " + string.Join(", ", unused));
    }

    [Fact]
    public void KeysBuiltAtRunTime_HaveTranslations()
    {
        // Two error codes deliberately show the server's English text (see LocalizationTests).
        var exceptions = new[] { "err." + ErrorCodes.Unknown, "err." + ErrorCodes.WordInvalid };

        var missing = KeysBuiltAtRunTime().Except(exceptions).Where(k => !Texts.All.ContainsKey(k)).ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryLanguageColumn_IsWrittenInItsOwnScript()
    {
        var problems = new List<string>();
        foreach (var (key, texts) in Texts.All)
        {
            var english = Plain(texts.En);
            foreach (var language in Columns)
            {
                var text = Plain(texts.For(language));
                var problem = language switch
                {
                    "ru" when Ukrainian().IsMatch(text) => "Ukrainian letters in the Russian column",
                    "uk" when RussianOnly().IsMatch(text) => "Russian-only letters in the Ukrainian column",
                    "ru" or "uk" when !Cyrillic().IsMatch(text) && text != english => "no Cyrillic",
                    "ar" when !Arabic().IsMatch(text) && text != english => "no Arabic script",
                    "zh" when !Chinese().IsMatch(text) && text != english => "no Chinese characters",
                    "en" or "nl" or "fr" or "de" or "es" when Cyrillic().IsMatch(text) || Arabic().IsMatch(text) || Chinese().IsMatch(text)
                        => "non-Latin script",
                    _ => null
                };
                if (problem is not null) problems.Add($"{key} [{language}]: {problem}");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void EveryInterfaceLanguage_HasItsTexts()
    {
        var anyText = Texts.All.Values.First();

        Assert.All(Loc.Languages, l => Assert.False(string.IsNullOrEmpty(anyText.For(l.Code)), l.Code));
    }

    /// <summary>Keys put together in code from lists: error codes, rules, medals, medal tiers (Core), themes (client).</summary>
    private static IEnumerable<string> KeysBuiltAtRunTime() =>
        ErrorCodes.All.Select(code => "err." + code)
            .Concat(ThemeService.All.Select(t => "theme." + t.Code))
            .Concat(Rules.All.SelectMany(r => new[] { $"rule.{r.Tag}.title", $"rule.{r.Tag}.text" }))
            .Concat(Medals.All.Select(a => "medal." + a.Code))
            .Concat(Enumerable.Range(1, 3).SelectMany(tier => new[] { $"tier.{tier}", $"medal.tierLabel.{tier}" }));

    /// <summary>Literal keys in the client code: L["key"], L.Plural("key", …), loc["key"], this["key"], Plural("key", …) inside Loc.</summary>
    private static HashSet<string> KeysUsedInCode()
    {
        var client = Path.Combine(RepositoryRoot(), "src", "DeHetWoorden.Client");
        var files = Directory.EnumerateFiles(client, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".razor", StringComparison.Ordinal) || f.EndsWith(".cs", StringComparison.Ordinal))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                        && Path.GetFileName(f) != "Texts.cs");
        return files.SelectMany(f => KeyUse().Matches(File.ReadAllText(f)).Select(m => m.Groups["key"].Value))
            .Where(key => !key.EndsWith('.')) // "tier." + n: a prefix of a key built at run time
            .ToHashSet();
    }

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DeHetWoorden.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    /// <summary>Without placeholders and left-to-right isolate marks, so only real text is compared.</summary>
    private static string Plain(string value) => Placeholder().Replace(value, "").Replace("⁦", "").Replace("⁩", "");

    [GeneratedRegex(@"(?:\b(?:L|loc|this)(?:\.Plural\(|\[)|(?<![.\w])Plural\()""(?<key>[a-z][A-Za-z0-9_.-]*)""")]
    private static partial Regex KeyUse();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"\p{IsCyrillic}")]
    private static partial Regex Cyrillic();

    [GeneratedRegex("[іїєґІЇЄҐ]")]
    private static partial Regex Ukrainian();

    [GeneratedRegex("[ыэъёЫЭЪЁ]")]
    private static partial Regex RussianOnly();

    [GeneratedRegex(@"\p{IsArabic}")]
    private static partial Regex Arabic();

    [GeneratedRegex(@"[　-〿一-鿿＀-￯]")]
    private static partial Regex Chinese();
}

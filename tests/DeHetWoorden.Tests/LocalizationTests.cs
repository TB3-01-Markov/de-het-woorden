using System.Text.RegularExpressions;
using DeHetWoorden.Client.I18n;
using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests;

public partial class LocalizationTests
{
    private static readonly string[] Languages = Loc.Languages.Select(l => l.Code).ToArray();

    /// <summary>The texts of a key in the order of <see cref="Languages"/>.</summary>
    private static string[] ValuesOf(string key) => Languages.Select(Texts.All[key].For).ToArray();

    public static TheoryData<string> Keys()
    {
        var data = new TheoryData<string>();
        foreach (var key in Texts.All.Keys) data.Add(key);
        return data;
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void EveryText_HasAllLanguages_WithTheSamePlaceholders(string key)
    {
        var values = ValuesOf(key);

        Assert.All(values, v => Assert.False(string.IsNullOrWhiteSpace(v), $"{key} has an empty translation"));

        var expected = Placeholders(values[0]);
        for (var i = 1; i < values.Length; i++)
        {
            Assert.True(expected.SetEquals(Placeholders(values[i])), $"{key} ({Languages[i]}) has different placeholders");
        }
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void PluralTexts_HaveTheRightNumberOfForms(string key)
    {
        var values = ValuesOf(key);
        if (!values[0].Contains('|')) return;

        for (var i = 0; i < values.Length; i++)
        {
            var expected = Languages[i] switch { "ru" or "uk" => 3, "ar" => 6, "zh" => 1, _ => 2 };
            Assert.True(values[i].Split('|').Length == expected, $"{key} ({Languages[i]}) needs {expected} plural forms");
        }
    }

    [Fact]
    public void EveryRule_AndEveryMedal_IsTranslated()
    {
        foreach (var rule in Rules.All)
        {
            Assert.True(Texts.All.ContainsKey($"rule.{rule.Tag}.title"), rule.Tag);
            Assert.True(Texts.All.ContainsKey($"rule.{rule.Tag}.text"), rule.Tag);
        }

        foreach (var medal in Medals.All)
        {
            Assert.True(Texts.All.ContainsKey("medal." + medal.Code), medal.Code);
        }
    }

    [Fact]
    public void EveryErrorCode_IsTranslated()
    {
        // Unknown and word_invalid deliberately show the server's (more detailed) English text.
        foreach (var code in ErrorCodes.All.Except([ErrorCodes.Unknown, ErrorCodes.WordInvalid]))
        {
            Assert.True(Texts.All.ContainsKey("err." + code), $"err.{code} is missing in Texts");
        }
    }

    [Theory]
    [InlineData("ru", 1, 0)]
    [InlineData("ru", 3, 1)]
    [InlineData("ru", 5, 2)]
    [InlineData("ru", 11, 2)]
    [InlineData("ru", 21, 0)]
    [InlineData("uk", 22, 1)]
    [InlineData("uk", 14, 2)]
    [InlineData("en", 1, 0)]
    [InlineData("en", 0, 1)]
    [InlineData("fr", 0, 0)]
    [InlineData("fr", 2, 1)]
    [InlineData("es", 1, 0)]
    [InlineData("es", 2, 1)]
    [InlineData("ar", 0, 0)]
    [InlineData("ar", 1, 1)]
    [InlineData("ar", 2, 2)]
    [InlineData("ar", 3, 3)]
    [InlineData("ar", 10, 3)]
    [InlineData("ar", 11, 4)]
    [InlineData("ar", 99, 4)]
    [InlineData("ar", 100, 5)]
    [InlineData("ar", 103, 3)]
    [InlineData("zh", 1, 0)]
    [InlineData("zh", 25, 0)]
    public void PluralIndex_FollowsLanguageRules(string language, int n, int expected) =>
        Assert.Equal(expected, Loc.PluralIndex(language, n));

    [Fact]
    public void Word_TranslationFor_FallsBackToEnglish_AndDutchHasNone()
    {
        var word = new Word("huis", Article.Het, "house", TranslationRu: "дом", TranslationDe: "Haus", TranslationZh: "房子");

        Assert.Equal("дом", word.TranslationFor("ru"));
        Assert.Equal("Haus", word.TranslationFor("de"));
        Assert.Equal("房子", word.TranslationFor("zh"));
        Assert.Equal("house", word.TranslationFor("es"));
        Assert.Equal("house", word.TranslationFor("fr"));
        Assert.Equal("house", word.TranslationFor("en"));
        Assert.Null(word.TranslationFor("nl"));
    }

    [Fact]
    public void StarterWords_HaveAllTranslations() =>
        Assert.All(DefaultWords.All, w =>
        {
            Assert.False(string.IsNullOrWhiteSpace(w.TranslationFr), w.Text);
            Assert.False(string.IsNullOrWhiteSpace(w.TranslationRu), w.Text);
            Assert.False(string.IsNullOrWhiteSpace(w.TranslationUk), w.Text);
            Assert.False(string.IsNullOrWhiteSpace(w.TranslationDe), w.Text);
            Assert.False(string.IsNullOrWhiteSpace(w.TranslationEs), w.Text);
            Assert.False(string.IsNullOrWhiteSpace(w.TranslationAr), w.Text);
            Assert.False(string.IsNullOrWhiteSpace(w.TranslationZh), w.Text);
        });

    private static HashSet<string> Placeholders(string text) =>
        Placeholder().Matches(text).Select(m => m.Value).ToHashSet();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Placeholder();
}

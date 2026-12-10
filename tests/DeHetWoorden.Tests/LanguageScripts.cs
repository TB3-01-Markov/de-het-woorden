using System.Text.RegularExpressions;

namespace DeHetWoorden.Tests;

/// <summary>Is a text written in the script of its language? Catches swapped language columns.</summary>
internal static partial class LanguageScripts
{
    /// <summary>
    /// What is wrong with <paramref name="text"/> as a <paramref name="language"/> text, or null. A text equal to
    /// the English one is fine in any language (a placeholder-only text, a name).
    /// </summary>
    public static string? Problem(string language, string text, string english)
    {
        var plain = Plain(text);
        return language switch
        {
            "ru" when Ukrainian().IsMatch(plain) => "Ukrainian letters in the Russian column",
            "uk" when RussianOnly().IsMatch(plain) => "Russian-only letters in the Ukrainian column",
            "ru" or "uk" when !Cyrillic().IsMatch(plain) && plain != Plain(english) => "no Cyrillic",
            "ar" when !Arabic().IsMatch(plain) && plain != Plain(english) => "no Arabic script",
            "zh" when !Chinese().IsMatch(plain) && plain != Plain(english) => "no Chinese characters",
            "en" or "nl" or "fr" or "de" or "es" when Cyrillic().IsMatch(plain) || Arabic().IsMatch(plain) || Chinese().IsMatch(plain)
                => "non-Latin script",
            _ => null
        };
    }

    /// <summary>Without placeholders and left-to-right isolate marks, so only real text is compared.</summary>
    private static string Plain(string value) => Placeholder().Replace(value, "").Replace("⁦", "").Replace("⁩", "");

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

namespace DeHetWoorden.Core.Words;

/// <summary>A Dutch noun with its article and learning metadata.</summary>
/// <param name="Text">The noun without article, e.g. "huis".</param>
/// <param name="Article">The correct article.</param>
/// <param name="Translation">English translation.</param>
/// <param name="Example">Optional example sentence.</param>
/// <param name="Topic">Optional topic, e.g. "huis", "eten".</param>
/// <param name="RuleTag">Optional rule this word illustrates, e.g. "-je".</param>
/// <param name="TranslationFr">Optional French translation.</param>
/// <param name="TranslationRu">Optional Russian translation.</param>
/// <param name="TranslationUk">Optional Ukrainian translation.</param>
/// <param name="TranslationDe">Optional German translation.</param>
/// <param name="TranslationEs">Optional Spanish translation.</param>
/// <param name="TranslationAr">Optional Arabic translation.</param>
/// <param name="TranslationZh">Optional Chinese (simplified) translation.</param>
public sealed record Word(
    string Text,
    Article Article,
    string Translation,
    string? Example = null,
    string? Topic = null,
    string? RuleTag = null,
    string? TranslationFr = null,
    string? TranslationRu = null,
    string? TranslationUk = null,
    string? TranslationDe = null,
    string? TranslationEs = null,
    string? TranslationAr = null,
    string? TranslationZh = null)
{
    /// <summary>The noun with its article, e.g. "het huis".</summary>
    public string WithArticle => Format(Article, Text);

    /// <summary>"het" + "huis" → "het huis".</summary>
    public static string Format(Article article, string text) => $"{article.ToString().ToLowerInvariant()} {text}";

    /// <summary>
    /// The translation for a language code (en, nl, fr, de, es, ru, uk, ar, zh). Dutch gets none (full immersion);
    /// a missing translation falls back to English.
    /// </summary>
    public string? TranslationFor(string language) => language switch
    {
        "nl" => null,
        "fr" => TranslationFr ?? Translation,
        "de" => TranslationDe ?? Translation,
        "es" => TranslationEs ?? Translation,
        "ar" => TranslationAr ?? Translation,
        "zh" => TranslationZh ?? Translation,
        "ru" => TranslationRu ?? Translation,
        "uk" => TranslationUk ?? Translation,
        _ => Translation
    };
}

namespace DeHetWoorden.Client.Theory;

/// <summary>
/// The texts of the theory lessons, one file per language (TheoryTexts.Ru.cs…), keyed by block id. They are
/// kept apart from Texts.cs, which holds the short interface texts. Every interface language has its own
/// lesson texts (a test checks it); English is only the fallback for a language added later.
/// </summary>
public static partial class TheoryTexts
{
    /// <summary>The languages that have their own lesson texts.</summary>
    public static readonly IReadOnlyList<string> Languages = ["en", "nl", "fr", "de", "es", "ru", "uk", "ar", "zh"];

    public static IReadOnlyDictionary<string, string> For(string language) => language switch
    {
        "nl" => Nl,
        "fr" => Fr,
        "de" => De,
        "es" => Es,
        "ru" => Ru,
        "uk" => Uk,
        "ar" => Ar,
        "zh" => Zh,
        _ => En,
    };
}

namespace DeHetWoorden.Client.Theory;

/// <summary>
/// The texts of the theory lessons, one file per language (TheoryTexts.Ru.cs…), keyed by block id. They are
/// kept apart from Texts.cs, which holds the short interface texts. A language without its own lesson texts
/// shows the English ones.
/// </summary>
public static partial class TheoryTexts
{
    /// <summary>The languages that have their own lesson texts.</summary>
    public static readonly IReadOnlyList<string> Languages = ["en", "ru"];

    public static IReadOnlyDictionary<string, string> For(string language) => language switch
    {
        "ru" => Ru,
        _ => En,
    };
}

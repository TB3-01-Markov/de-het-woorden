namespace DeHetWoorden.Core.Words;

/// <summary>A pattern that predicts the article of a group of nouns.</summary>
public sealed record RuleInfo(string Tag, string Title, string Explanation, Article? Article, IReadOnlyList<string> Exceptions);

public static class Rules
{
    public static readonly IReadOnlyList<RuleInfo> All =
    [
        new("-je", "Diminutives (-je)", "Words ending in -je, -tje, -pje or -etje are always het.", Article.Het, []),
        new("ge-", "Words starting with ge-", "Most nouns that start with an unstressed ge- are het.", Article.Het,
            ["de gedachte", "de geschiedenis", "de gemeente", "de geur"]),
        new("-heid", "Words ending in -heid", "Nouns ending in -heid are always de.", Article.De, []),
        new("-ing", "Words ending in -ing", "Nouns made from a verb + -ing are de.", Article.De, []),
        new("-tie", "Words ending in -tie", "Nouns ending in -tie are de.", Article.De, []),
        new("-teit", "Words ending in -teit", "Nouns ending in -teit are de.", Article.De, []),
        new("-um", "Words ending in -um", "Nouns of Latin origin ending in -um are usually het.", Article.Het, ["de datum"]),
        new("-isme", "Words ending in -isme", "Nouns ending in -isme are het.", Article.Het, []),
        new("infinitief", "Verbs used as nouns", "A verb used as a noun is het: het eten, het leven, het werken.", Article.Het, []),
        new("persoon", "People", "Words for people are usually de: de man, de leraar.", Article.De, ["het kind", "het meisje"]),
    ];

    /// <summary>Plurals always take de; shown as a general tip.</summary>
    public const string PluralTip = "All plurals take de: het huis → de huizen.";

    public static RuleInfo? Find(string? tag) =>
        tag is null ? null : All.FirstOrDefault(r => string.Equals(r.Tag, tag, StringComparison.OrdinalIgnoreCase));
}

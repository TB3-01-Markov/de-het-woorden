namespace DeHetWoorden.Core.Words;

/// <summary>A Dutch noun with its article and learning metadata.</summary>
/// <param name="Text">The noun without article, e.g. "huis".</param>
/// <param name="Article">The correct article.</param>
/// <param name="Translation">English translation.</param>
/// <param name="Example">Optional example sentence.</param>
/// <param name="Topic">Optional topic, e.g. "huis", "eten".</param>
/// <param name="RuleTag">Optional rule this word illustrates, e.g. "-je".</param>
public sealed record Word(
    string Text,
    Article Article,
    string Translation,
    string? Example = null,
    string? Topic = null,
    string? RuleTag = null)
{
    /// <summary>The noun with its article, e.g. "het huis".</summary>
    public string WithArticle => $"{Article.ToString().ToLowerInvariant()} {Text}";
}

using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Core.Training;

/// <summary>
/// One question. Without a <see cref="Prompt"/> the word is shown alone and the answers are "de" / "het".
/// With a prompt the word appears in a sentence with a gap ("___") and the answer labels can be
/// demonstratives (deze / dit, die / dat) — the underlying answer is still the article.
/// </summary>
public sealed record TrainingItem(Word Word, string? Prompt = null, string DeLabel = "de", string HetLabel = "het")
{
    public string LabelFor(Article article) => article == Article.De ? DeLabel : HetLabel;

    /// <summary>The prompt with the correct answer filled in.</summary>
    public string Solved => Prompt is null ? Word.WithArticle : Prompt.Replace(SentencePrompts.Gap, LabelFor(Word.Article));
}

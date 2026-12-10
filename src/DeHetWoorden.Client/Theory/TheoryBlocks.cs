namespace DeHetWoorden.Client.Theory;

/// <summary>
/// A theory lesson: its address (/theory/{Slug}) and its blocks. The Dutch in a lesson is written here, once for
/// every interface language; the rest of the text comes from the language files (<see cref="TheoryTexts"/>),
/// looked up by the block's id. A text refers to the block's Dutch fragments as {0}, {1}… so every language can
/// put them where its word order needs them.
/// </summary>
/// <remarks>
/// Markup, no HTML: in texts and Dutch fragments **bold**; in Dutch fragments {de} / {het} (or {De} / {Het}) is an
/// article, shown in its colour and checked against the word list by the tests. A suffix is written with a
/// non-breaking hyphen (‑heid), so a line never ends with a lone "-".
/// </remarks>
public sealed record Lesson(string Slug, IReadOnlyList<Block> Blocks);

/// <summary>A piece of a lesson. <see cref="Id"/> is the key of its text in the language files.</summary>
public abstract record Block(string Id);

/// <summary>A section heading.</summary>
public sealed record Heading(string Id, params string[] Dutch) : Block(Id);

/// <summary>A paragraph.</summary>
public sealed record Paragraph(string Id, params string[] Dutch) : Block(Id);

/// <summary>A highlighted tip.</summary>
public sealed record Tip(string Id, params string[] Dutch) : Block(Id);

/// <summary>A list item, optionally with links to the rule cards it summarises. Neighbouring items form one list.</summary>
public sealed record Bullet(string Id, string[] Dutch, params string[] RuleTags) : Block(Id);

/// <summary>
/// Dutch examples on one line. A translated example has its translation under "{Id}.{index}"; the Dutch
/// interface shows no translations, like the rest of the app.
/// </summary>
public sealed record Examples(string Id, params Example[] Items) : Block(Id)
{
    public string TranslationKey(int index) => $"{Id}.{index}";
}

/// <param name="Dutch">The example (markup allowed).</param>
/// <param name="Translated">Whether it has a translation in the language files.</param>
/// <param name="Note">Dutch shown after the translation, e.g. the noun with its article.</param>
public sealed record Example(string Dutch, bool Translated = true, string? Note = null);

/// <summary>
/// A de-word next to a het-word, one row per phenomenon. Texts: the caption under <see cref="Block.Id"/>,
/// the column headings under "{Id}.de" and "{Id}.het", each row's label under "{Id}.{row id}".
/// </summary>
public sealed record Comparison(string Id, params ComparisonRow[] Rows) : Block(Id)
{
    public string DeHeadingKey => Id + ".de";

    public string HetHeadingKey => Id + ".het";

    public string LabelKey(ComparisonRow row) => $"{Id}.{row.Id}";
}

public sealed record ComparisonRow(string Id, string De, string Het);

/// <summary>Links to rule cards (/rules/{tag}); the link text is the card's own title.</summary>
public sealed record RuleLinks(string Id, params string[] Tags) : Block(Id);

/// <summary>Buttons at the end of a lesson. Their labels are interface texts (Texts.cs), not lesson texts.</summary>
public sealed record Actions(string Id, params LessonAction[] Items) : Block(Id);

/// <param name="TextKey">Key of the label in Texts.cs.</param>
/// <param name="Href">Where the button leads.</param>
/// <param name="ArgumentKey">Key of a text put into the label's {0}, if it has one.</param>
public sealed record LessonAction(string TextKey, string Href, string? ArgumentKey = null);

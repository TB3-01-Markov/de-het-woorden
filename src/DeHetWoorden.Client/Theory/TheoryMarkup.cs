using System.Text;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Client.Theory;

public enum SegmentKind
{
    /// <summary>Plain text.</summary>
    Text,

    /// <summary>A Dutch fragment of the block, by <see cref="Segment.Index"/> (texts only).</summary>
    Dutch,

    /// <summary>An article, shown in its colour (Dutch fragments only).</summary>
    Article,
}

/// <param name="Text">The text, or the article as written (de, De, het, Het).</param>
/// <param name="Bold">Inside **…**.</param>
/// <param name="Index">For <see cref="SegmentKind.Dutch"/>: which fragment.</param>
public readonly record struct Segment(SegmentKind Kind, string Text, bool Bold, int Index = -1)
{
    public Article ArticleValue => Text.Equals("het", StringComparison.OrdinalIgnoreCase) ? Article.Het : Article.De;
}

/// <summary>Reads the small markup of the lessons (see <see cref="Lesson"/>). Anything unknown is an error, not text.</summary>
public static class TheoryMarkup
{
    /// <summary>A lesson text: **bold** and {0}, {1}… for the block's Dutch fragments.</summary>
    public static IReadOnlyList<Segment> Text(string text) => Parse(text, dutch: false);

    /// <summary>A Dutch fragment: **bold** and {de} / {het} for articles.</summary>
    public static IReadOnlyList<Segment> Dutch(string text) => Parse(text, dutch: true);

    private static List<Segment> Parse(string text, bool dutch)
    {
        var segments = new List<Segment>();
        var plain = new StringBuilder();
        var bold = false;

        void Flush()
        {
            if (plain.Length == 0) return;
            segments.Add(new Segment(SegmentKind.Text, plain.ToString(), bold));
            plain.Clear();
        }

        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '*' && i + 1 < text.Length && text[i + 1] == '*')
            {
                Flush();
                bold = !bold;
                i++;
            }
            else if (text[i] == '{')
            {
                var end = text.IndexOf('}', i);
                if (end < 0) throw new FormatException($"Unclosed {{ in \"{text}\".");
                var token = text[(i + 1)..end];
                Flush();
                segments.Add(Token(token, text, dutch, bold));
                i = end;
            }
            else if (text[i] == '}')
            {
                throw new FormatException($"Unopened }} in \"{text}\".");
            }
            else
            {
                plain.Append(text[i]);
            }
        }

        Flush();
        if (bold) throw new FormatException($"Unclosed ** in \"{text}\".");
        return segments;
    }

    private static Segment Token(string token, string text, bool dutch, bool bold)
    {
        if (dutch && token is "de" or "De" or "het" or "Het") return new Segment(SegmentKind.Article, token, bold);
        if (!dutch && int.TryParse(token, out var index) && index >= 0) return new Segment(SegmentKind.Dutch, "", bold, index);
        throw new FormatException($"Unknown {{{token}}} in \"{text}\".");
    }
}

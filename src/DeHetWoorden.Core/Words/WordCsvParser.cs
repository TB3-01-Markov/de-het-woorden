namespace DeHetWoorden.Core.Words;

/// <summary>
/// Parses the word list. Format: one word per line, semicolon-separated:
/// <c>text;article;translation;example;topic;ruleTag;fr;ru;uk;de;es;ar;zh</c> (translation = English; the columns after it
/// are optional, so files from before the later-added languages still work).
/// The first line is a header. Empty lines and lines starting with '#' are skipped.
/// </summary>
public static class WordCsvParser
{
    public static IReadOnlyList<Word> Parse(string csv)
    {
        var words = new List<Word>();
        var lines = csv.Split('\n');

        for (var i = 1; i < lines.Length; i++)
        {
            if (IsSkipped(lines[i]))
            {
                continue;
            }

            words.Add(ParseLine(lines[i], lineNumber: i + 1));
        }

        return words;
    }

    /// <summary>Empty lines and comments (#) carry no word.</summary>
    public static bool IsSkipped(string line)
    {
        var trimmed = line.Trim();
        return trimmed.Length == 0 || trimmed.StartsWith('#');
    }

    /// <summary>One word line. Throws <see cref="FormatException"/> with "Line {lineNumber}: …".</summary>
    public static Word ParseLine(string line, int lineNumber)
    {
        var parts = line.Trim().Split(';');
        if (parts.Length < 3)
        {
            throw new FormatException($"Line {lineNumber}: expected at least 3 columns, got {parts.Length}.");
        }

        if (!Enum.TryParse<Article>(parts[1].Trim(), ignoreCase: true, out var article))
        {
            throw new FormatException($"Line {lineNumber}: unknown article '{parts[1]}'.");
        }

        return new Word(
                Text: parts[0].Trim(),
                Article: article,
                Translation: parts[2].Trim(),
                Example: Optional(parts, 3),
                Topic: Optional(parts, 4),
                RuleTag: Optional(parts, 5),
                TranslationFr: Optional(parts, 6),
                TranslationRu: Optional(parts, 7),
                TranslationUk: Optional(parts, 8),
                TranslationDe: Optional(parts, 9),
                TranslationEs: Optional(parts, 10),
                TranslationAr: Optional(parts, 11),
                TranslationZh: Optional(parts, 12));
    }

    private static string? Optional(string[] parts, int index) =>
        index < parts.Length && !string.IsNullOrWhiteSpace(parts[index]) ? parts[index].Trim() : null;
}

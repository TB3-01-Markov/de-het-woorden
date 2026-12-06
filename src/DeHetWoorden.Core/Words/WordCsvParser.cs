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
            var line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var parts = line.Split(';');
            if (parts.Length < 3)
            {
                throw new FormatException($"Line {i + 1}: expected at least 3 columns, got {parts.Length}.");
            }

            if (!Enum.TryParse<Article>(parts[1].Trim(), ignoreCase: true, out var article))
            {
                throw new FormatException($"Line {i + 1}: unknown article '{parts[1]}'.");
            }

            words.Add(new Word(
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
                TranslationZh: Optional(parts, 12)));
        }

        return words;
    }

    private static string? Optional(string[] parts, int index) =>
        index < parts.Length && !string.IsNullOrWhiteSpace(parts[index]) ? parts[index].Trim() : null;
}

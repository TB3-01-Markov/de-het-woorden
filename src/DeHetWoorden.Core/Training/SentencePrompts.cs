using System.Globalization;
using System.Text.RegularExpressions;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Core.Training;

/// <summary>Builds fill-the-gap sentences for the Sentences mode.</summary>
public static class SentencePrompts
{
    public const string Gap = "___";

    private static readonly (string Template, string De, string Het)[] Templates =
    [
        ("Waar is ___ {0}?", "de", "het"),
        ("Is ___ {0} hier van jou?", "deze", "dit"),
        ("Ik vind ___ {0} daar mooi.", "die", "dat"),
    ];

    public static TrainingItem Create(Word word, Random random)
    {
        // Prefer the word's own example sentence when it contains "de/het <word>".
        if (word.Example is not null && random.Next(2) == 0)
        {
            var pattern = $@"\b(de|het)\s+{Regex.Escape(word.Text)}\b";
            var match = Regex.Match(word.Example, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var prompt = word.Example.Remove(match.Index, match.Groups[1].Length).Insert(match.Index, Gap);
                return new TrainingItem(word, prompt);
            }
        }

        var (template, de, het) = Templates[random.Next(Templates.Length)];
        return new TrainingItem(word, string.Format(CultureInfo.InvariantCulture, template, word.Text), de, het);
    }
}

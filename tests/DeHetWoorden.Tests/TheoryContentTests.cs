using System.Text.RegularExpressions;
using DeHetWoorden.Client.I18n;
using DeHetWoorden.Client.Theory;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests;

/// <summary>
/// The theory lessons are complete in every language that has them, their markup is valid, and their Dutch agrees
/// with the word list: a word from the list has the same article in a lesson, and a plural never takes het.
/// </summary>
public partial class TheoryContentTests
{
    public static TheoryData<string> Languages => [.. TheoryTexts.Languages];

    [Fact]
    public void EveryInterfaceLanguage_HasItsOwnLessonTexts()
    {
        Assert.Equal(Loc.Languages.Select(l => l.Code).Order(), TheoryTexts.Languages.Order());
        Assert.All(TheoryTexts.Languages.Where(l => l != "en"), l => Assert.NotSame(TheoryTexts.For("en"), TheoryTexts.For(l)));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryBlock_HasItsText_AndNoTextIsLeftOver(string language)
    {
        var expected = TextKeys(language).Keys.ToHashSet();
        var actual = TheoryTexts.For(language).Keys.ToHashSet();

        Assert.Empty(expected.Except(actual).Order());
        Assert.Empty(actual.Except(expected).Order());
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void NoText_IsEmpty(string language) =>
        Assert.Empty(TheoryTexts.For(language).Where(t => string.IsNullOrWhiteSpace(t.Value)).Select(t => t.Key));

    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryText_IsValid_AndUsesExactlyTheDutchOfItsBlock(string language)
    {
        var problems = new List<string>();
        foreach (var (key, dutchCount) in TextKeys(language))
        {
            if (!TheoryTexts.For(language).TryGetValue(key, out var text)) continue; // reported by the completeness test
            try
            {
                var used = TheoryMarkup.Text(text).Where(s => s.Kind == SegmentKind.Dutch).Select(s => s.Index).ToHashSet();
                if (!used.SetEquals(Enumerable.Range(0, dutchCount)))
                {
                    problems.Add($"{key}: uses {{{string.Join(",", used.Order())}}}, the block has {dutchCount} Dutch fragment(s)");
                }
            }
            catch (FormatException e)
            {
                problems.Add($"{key}: {e.Message}");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryText_IsWrittenInTheScriptOfItsLanguage(string language)
    {
        var english = TheoryTexts.For("en");
        var problems = TheoryTexts.For(language)
            .Select(t => (t.Key, Problem: LanguageScripts.Problem(language, t.Value, english.GetValueOrDefault(t.Key, ""))))
            .Where(t => t.Problem is not null)
            .Select(t => $"{t.Key}: {t.Problem}")
            .ToList();

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void AllDutch_IsValidMarkup()
    {
        var problems = new List<string>();
        foreach (var dutch in AllDutch())
        {
            try
            {
                TheoryMarkup.Dutch(dutch);
            }
            catch (FormatException e)
            {
                problems.Add(e.Message);
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Articles_MatchTheWordList()
    {
        var mismatches = ArticledWords()
            .Where(a => WordList.TryGetValue(a.Noun, out var article) && article != a.Article)
            .Select(a => $"{a.Article} {a.Noun} (the word list says {WordList[a.Noun]}) in \"{a.Source}\"")
            .ToList();

        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        Assert.True(ArticledWords().Count(a => WordList.ContainsKey(a.Noun)) >= 20, "The lessons should mostly use words of the app.");
    }

    [Fact]
    public void Plurals_TakeDe()
    {
        var plurals = WordList.Keys.SelectMany(PluralCandidates).ToHashSet();

        var wrong = ArticledWords().Where(a => a.Article == Article.Het && plurals.Contains(a.Noun)).Select(a => a.Source).ToList();

        Assert.Empty(wrong);
        Assert.Contains(ArticledWords(), a => a.Noun == "boeken" && a.Article == Article.De); // the check does see plurals
    }

    [Fact]
    public void RuleLinks_LeadToExistingRules()
    {
        var tags = TheoryLessons.All.SelectMany(l => l.Blocks)
            .SelectMany(b => b switch { Bullet bullet => bullet.RuleTags, RuleLinks links => links.Tags, _ => [] })
            .ToList();

        Assert.NotEmpty(tags);
        Assert.All(tags, tag => Assert.NotNull(Rules.Find(tag)));
    }

    [Fact]
    public void BlockIds_AndLessonAddresses_AreUnique()
    {
        var ids = TheoryLessons.All.SelectMany(l => l.Blocks).Select(b => b.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(TheoryLessons.All.Count, TheoryLessons.All.Select(l => l.Slug).Distinct().Count());
    }

    /// <summary>
    /// Every text a language must have, with the number of Dutch fragments it refers to. Dutch has no translations
    /// of examples (full immersion, as in the rest of the app), so there they count as left over.
    /// </summary>
    private static Dictionary<string, int> TextKeys(string language)
    {
        var keys = new Dictionary<string, int>();
        foreach (var block in TheoryLessons.All.SelectMany(l => l.Blocks))
        {
            switch (block)
            {
                case Heading h: keys[h.Id] = h.Dutch.Length; break;
                case Paragraph p: keys[p.Id] = p.Dutch.Length; break;
                case Tip t: keys[t.Id] = t.Dutch.Length; break;
                case Bullet b: keys[b.Id] = b.Dutch.Length; break;
                case Examples e when language != "nl":
                    for (var i = 0; i < e.Items.Length; i++)
                    {
                        if (e.Items[i].Translated) keys[e.TranslationKey(i)] = 0;
                    }

                    break;
                case Comparison c:
                    keys[c.Id] = 0;
                    keys[c.DeHeadingKey] = 0;
                    keys[c.HetHeadingKey] = 0;
                    foreach (var row in c.Rows) keys[c.LabelKey(row)] = 0;
                    break;
            }
        }

        return keys;
    }

    private static IEnumerable<string> AllDutch() =>
        TheoryLessons.All.SelectMany(l => l.Blocks).SelectMany(block => block switch
        {
            Heading h => h.Dutch,
            Paragraph p => p.Dutch,
            Tip t => t.Dutch,
            Bullet b => b.Dutch,
            Examples e => e.Items.SelectMany(i => i.Note is null ? [i.Dutch] : new[] { i.Dutch, i.Note }),
            Comparison c => c.Rows.SelectMany(r => new[] { r.De, r.Het }),
            _ => [],
        });

    private static readonly Dictionary<string, Article> WordList =
        DefaultWords.All.ToDictionary(w => w.Text.ToLowerInvariant(), w => w.Article);

    /// <summary>
    /// Every {de} / {het} with the noun it belongs to: the first of the next three words that is in the word list
    /// or is a plural of one (so "{het} grote boek" is about "boek"); otherwise the next word.
    /// </summary>
    private static List<(Article Article, string Noun, string Source)> ArticledWords()
    {
        var plurals = WordList.Keys.SelectMany(PluralCandidates).ToHashSet();
        var found = new List<(Article, string, string)>();
        foreach (var dutch in AllDutch())
        {
            foreach (Match m in ArticleAndRest().Matches(dutch.Replace("**", "")))
            {
                var words = Word().Matches(m.Groups["rest"].Value).Select(w => w.Value.ToLowerInvariant()).Take(3).ToList();
                if (words.Count == 0) continue;
                var noun = words.FirstOrDefault(w => WordList.ContainsKey(w) || plurals.Contains(w)) ?? words[0];
                found.Add((m.Groups["article"].Value.Equals("het", StringComparison.OrdinalIgnoreCase) ? Article.Het : Article.De, noun, dutch));
            }
        }

        return found;
    }

    /// <summary>Likely plural forms of a word (enough for the words the lessons use).</summary>
    private static IEnumerable<string> PluralCandidates(string word)
    {
        yield return word + "en";
        yield return word + "s";
        yield return word + "eren";
        if (word.EndsWith('e')) yield return word + "n";
        yield return word + word[^1] + "en"; // bed → bedden
        if (word.EndsWith('s')) yield return word[..^1] + "zen"; // huis → huizen
        if (word.EndsWith('f')) yield return word[..^1] + "ven";
        var longVowel = LongVowel().Match(word); // boom → bomen, raam → ramen
        if (longVowel.Success) yield return word[..longVowel.Index] + longVowel.Value[0] + word[(longVowel.Index + 2)..] + "en";
    }

    [GeneratedRegex(@"\{(?<article>de|het|De|Het)\}(?<rest>[^{]*)")]
    private static partial Regex ArticleAndRest();

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();

    [GeneratedRegex(@"(aa|ee|oo|uu)[^aeiou]$")]
    private static partial Regex LongVowel();
}

using System.Globalization;
using System.Text.RegularExpressions;
using DeHetWoorden.Client.Services;

namespace DeHetWoorden.Tests;

/// <summary>
/// Text and controls stay readable in every theme (WCAG AA): normal text at least 4.5:1, large or bold text,
/// borders and the focus ring at least 3:1, on the backgrounds they are used on.
/// </summary>
public partial class ColorContrastTests
{
    public static TheoryData<string> Themes => [.. ThemeService.All.Select(t => t.Code).Where(c => c is not ThemeService.System)];

    /// <summary>(text, background, minimum, where).</summary>
    private static readonly (string Text, string Background, double Minimum, string Where)[] Pairs =
    [
        ("--ink", "--bg", 4.5, "text on the page"),
        ("--ink", "--card", 4.5, "text in a card"),
        ("--muted", "--bg", 4.5, "grey hints on the page"),
        ("--muted", "--card", 4.5, "grey hints in a card"),
        ("--accent", "--card", 4.5, "links and the app name"),
        ("--on-accent", "--accent", 4.5, "text of the main button"),
        ("--accent", "--bg", 3.0, "keyboard focus ring"),
        ("--de", "--de-soft", 4.5, "the de button (its label is small on a phone)"),
        ("--het", "--het-soft", 4.5, "the het button (its label is small on a phone)"),
        ("--de", "--card", 4.5, "a de word in a list"),
        ("--het", "--card", 4.5, "a het word in a list"),
        ("--ok-text", "--card", 4.5, "green text (points, new record)"),
        ("--bad", "--card", 4.5, "error text"),
        ("--warn", "--card", 4.5, "warning text"),
        ("--on-fill", "--ok", 4.5, "text on the green result card"),
        ("--on-fill", "--bad-fill", 4.5, "text on the red result card"),
        ("--ok", "--card", 3.0, "green bars of the week chart"),
        ("--chart-wrong", "--card", 3.0, "red bars of the week chart"),
        ("--ink", "--highlight", 4.5, "own row in a leaderboard"),
        ("--de", "--bg", 4.5, "a de word on the page"),
        ("--het", "--bg", 4.5, "a het word on the page"),
        ("--ok-text", "--bg", 4.5, "green text on the page"),
        ("--bad", "--bg", 4.5, "error text on the page"),
        ("--warn", "--bg", 4.5, "warning text on the page"),
        ("--accent", "--accent-soft", 4.5, "the chosen page in the menu"),
        ("--ink", "--accent-soft", 4.5, "the chosen language and theme"),
        ("--accent", "--card", 3.0, "keyboard focus ring on a card"),
        ("--muted", "--surface-2", 4.5, "the other options of a switch"),
        ("--ink", "--raised", 4.5, "the chosen option of a switch"),
        ("--ink", "--input-bg", 4.5, "typed text"),
        ("--muted", "--input-bg", 4.5, "a hint in an empty text field"),
        ("--field-border", "--input-bg", 3.0, "the frame of a text field"),
        ("--field-border", "--card", 3.0, "the frame of a text field in a card"),
        ("--ink", "--flash-ok", 4.5, "a word after a right answer"),
        ("--ink", "--flash-bad", 4.5, "a word after a wrong answer"),
        ("--ink", "--surface-2", 4.5, "text on grey"),
        ("--ink", "--code-bg", 4.5, "a room code"),
        ("--muted", "--code-bg", 4.5, "the CSV example (admin)"),
        ("--accent", "--bg", 4.5, "a link on the page (lessons)"),
        ("--de", "--highlight", 4.5, "a de-word in a tip (lessons)"),
        ("--het", "--highlight", 4.5, "a het-word in a tip (lessons)"),
        ("--ink", "--editing-bg", 4.5, "the word being edited (admin)"),
    ];

    /// <summary>
    /// The plain light theme keeps today's colours, so it keeps its known weak spots: het, error and warning
    /// text, grey text on a switch and on code, small white text on the green and red result cards, the faint
    /// frame of a text field, pale red chart bars and white podium digits. The strong light theme is the same
    /// theme with them fixed. Any other gap, in any theme, is a mistake.
    /// </summary>
    private static readonly string[] KnownInPlainLight =
    [
        "--het on --card", "--het on --bg", "--het on --het-soft", "--het on --highlight", "--bad on --card", "--bad on --bg", "--warn on --card", "--warn on --bg",
        "--muted on --surface-2", "--muted on --code-bg", "--field-border on --input-bg", "--field-border on --card",
        "--on-fill on --ok", "--on-fill on --bad-fill", "--chart-wrong on --card",
        "--podium-text on gold", "--podium-text on silver", "--podium-text on bronze",
    ];

    [Theory]
    [MemberData(nameof(Themes))]
    public void Theme_IsReadable(string theme)
    {
        var colours = Stylesheet.Colours(Stylesheet.Read(), theme);

        var gaps = Pairs
            .Select(p => (p, Ratio: Contrast(colours[p.Text], colours[p.Background])))
            .Where(x => x.Ratio < x.p.Minimum)
            .Select(x => $"{x.p.Text} on {x.p.Background}")
            .Where(gap => theme != "light" || !KnownInPlainLight.Contains(gap))
            .ToList();

        Assert.Empty(gaps);
    }

    /// <summary>The big rank digits (bold, large text: 3:1) on the gold, silver and bronze blocks, which look the same in every theme.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public void Theme_PodiumDigitsAreReadable(string theme)
    {
        var css = Stylesheet.Read();
        var digits = Stylesheet.Colours(css, theme)["--podium-text"];
        var blocks = PodiumBlock().Matches(css).ToDictionary(m => m.Groups["rank"].Value switch { "1" => "gold", "2" => "silver", _ => "bronze" }, m => m.Groups["colour"].Value);

        Assert.Equal(3, blocks.Count);
        var gaps = blocks
            .Where(b => Contrast(digits, b.Value) < 3.0)
            .Select(b => $"--podium-text on {b.Key}")
            .Where(gap => theme != "light" || !KnownInPlainLight.Contains(gap))
            .ToList();

        Assert.Empty(gaps);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Theme_DefinesTheColoursItUses(string theme)
    {
        var colours = Stylesheet.Colours(Stylesheet.Read(), theme);

        Assert.All(Pairs, p => Assert.True(IsColour(colours[p.Text]) && IsColour(colours[p.Background]), $"{p.Text} / {p.Background}"));
    }

    private static bool IsColour(string value) => value.StartsWith('#') && value.Length is 4 or 7;

    private static double Contrast(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 3) hex = string.Concat(hex.Select(c => $"{c}{c}"));

        double Channel(int i)
        {
            var c = int.Parse(hex.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(0)) + (0.7152 * Channel(2)) + (0.0722 * Channel(4));
    }

    [GeneratedRegex(@"\.podium \.rank-(?<rank>[123]) \.block \{[^}]*background: (?<colour>#[0-9a-fA-F]{6})")]
    private static partial Regex PodiumBlock();
}

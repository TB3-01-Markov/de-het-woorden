using System.Globalization;
using System.Text.RegularExpressions;

namespace DeHetWoorden.Tests;

/// <summary>
/// Small text colours in app.css stay readable: at least 4.5:1 (WCAG AA) on the backgrounds they are used on.
/// </summary>
public partial class ColorContrastTests
{
    [Theory]
    [InlineData("--muted", "--bg")]     // grey hints on the page
    [InlineData("--muted", "--card")]   // grey hints in cards
    [InlineData("--ok-text", "--bg")]   // "New record!" under a round
    [InlineData("--ok-text", "--card")] // the points pop-up on the word card
    [InlineData("--ink", "--bg")]
    public void TextColor_IsReadable(string text, string background)
    {
        var colors = Variables();

        var ratio = Contrast(colors[text], colors[background]);

        Assert.True(ratio >= 4.5, $"{text} on {background}: {ratio:0.00}:1");
    }

    private static Dictionary<string, string> Variables()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DeHetWoorden.sln"))) dir = dir.Parent;
        var css = File.ReadAllText(Path.Combine(dir!.FullName, "src", "DeHetWoorden.Client", "wwwroot", "css", "app.css"));
        return ColorVariable().Matches(css).ToDictionary(m => m.Groups["name"].Value, m => m.Groups["hex"].Value);
    }

    private static double Contrast(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int i)
        {
            var c = int.Parse(hex.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(0)) + (0.7152 * Channel(2)) + (0.0722 * Channel(4));
    }

    [GeneratedRegex(@"(?<name>--[a-z-]+):\s*#(?<hex>[0-9a-fA-F]{6})\b")]
    private static partial Regex ColorVariable();
}

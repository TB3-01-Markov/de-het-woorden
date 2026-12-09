using System.Text.RegularExpressions;
using DeHetWoorden.Client.Services;

namespace DeHetWoorden.Tests;

/// <summary>
/// Colours in app.css live in variables, so a theme can change them all in one block.
/// A colour written straight into a rule would stay the same in every theme.
/// </summary>
public partial class ThemeStylesheetTests
{
    /// <summary>Colours that are the same in every theme on purpose.</summary>
    private static readonly string[] FixedOnPurpose =
    [
        ".qr: #fff",                    // a QR code is always dark on white, or phones cannot read it
        ".podium .rank-1 .block: #e6b422", // medal metals
        ".podium .rank-2 .block: #a8b0b8",
        ".podium .rank-3 .block: #cd7f32",
        "#blazor-error-ui: rgba(0, 0, 0, 0.2)",
    ];

    [Fact]
    public void Rules_UseVariablesForColours()
    {
        var css = Stylesheet.Read();

        var literals = Rule().Matches(Stylesheet.WithoutVariableBlocks(css))
            .SelectMany(rule => ColourLiteral().Matches(rule.Groups["body"].Value)
                .Select(colour => $"{rule.Groups["selector"].Value.Trim()}: {colour.Value}"))
            .ToList();

        Assert.Equal(FixedOnPurpose.Order(StringComparer.Ordinal), literals.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void DarkTheme_IsTheSame_ChosenOrFromTheDevice()
    {
        var css = Stylesheet.Read();

        var chosen = Stylesheet.Block(css, ":root[data-theme=\"dark\"]");
        var fromDevice = Stylesheet.Block(css, ":root:not([data-theme])");

        Assert.NotEmpty(chosen);
        Assert.Equal(chosen, fromDevice);
    }

    [Fact]
    public void EveryTheme_HasItsColours_AndItsBrowserBarColour()
    {
        var css = Stylesheet.Read();
        var page = Stylesheet.ReadIndexHtml();

        foreach (var theme in ThemeService.All.Select(t => t.Code).Where(c => c is not ThemeService.System))
        {
            if (theme != "light") Assert.NotEmpty(Stylesheet.Block(css, $":root[data-theme=\"{theme}\"]"));
            Assert.Matches($@"\b{theme}: ""#[0-9a-f]{{6}}""", page);
        }
    }

    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}")]
    private static partial Regex Rule();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b|rgba?\([^)]*\)")]
    private static partial Regex ColourLiteral();
}

/// <summary>Reads app.css for the style tests.</summary>
internal static partial class Stylesheet
{
    public static string Read() => File.ReadAllText(Path.Combine(Root(), "src", "DeHetWoorden.Client", "wwwroot", "css", "app.css"));

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DeHetWoorden.sln"))) dir = dir.Parent;
        return dir!.FullName;
    }

    public static string ReadIndexHtml() => File.ReadAllText(Path.Combine(Root(), "src", "DeHetWoorden.Client", "wwwroot", "index.html"));

    /// <summary>The declarations of the block with this selector, one per line, without comments.</summary>
    public static List<string> Block(string css, string selector)
    {
        var start = css.IndexOf(selector + " {", StringComparison.Ordinal);
        if (start < 0) return [];
        var open = css.IndexOf('{', start) + 1;
        var body = Comment().Replace(css[open..css.IndexOf('}', open)], "");
        return body.Split(';').Select(d => d.Trim()).Where(d => d.Length > 0).ToList();
    }

    /// <summary>The colour variables of a theme: those of :root, with the theme's own block on top.</summary>
    public static Dictionary<string, string> Colours(string css, string theme)
    {
        var colours = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var selector in theme == "light" ? [":root"] : new[] { ":root", $":root[data-theme=\"{theme}\"]" })
        {
            foreach (var declaration in Block(css, selector))
            {
                var parts = declaration.Split(':', 2);
                if (parts.Length == 2 && parts[0].StartsWith("--", StringComparison.Ordinal)) colours[parts[0].Trim()] = parts[1].Trim();
            }
        }

        return colours;
    }

    /// <summary>The stylesheet without comments and without the blocks that only set variables (:root and the themes).</summary>
    public static string WithoutVariableBlocks(string css) => VariableBlock().Replace(Comment().Replace(css, ""), "");

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@":root[^{]*\{[^{}]*\}")]
    private static partial Regex VariableBlock();
}

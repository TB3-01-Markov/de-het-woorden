using System.Text.RegularExpressions;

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

    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}")]
    private static partial Regex Rule();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b|rgba?\([^)]*\)")]
    private static partial Regex ColourLiteral();
}

/// <summary>Reads app.css for the style tests.</summary>
internal static partial class Stylesheet
{
    public static string Read()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DeHetWoorden.sln"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine(dir!.FullName, "src", "DeHetWoorden.Client", "wwwroot", "css", "app.css"));
    }

    /// <summary>The stylesheet without comments and without the blocks that only set variables (:root and the themes).</summary>
    public static string WithoutVariableBlocks(string css) => VariableBlock().Replace(Comment().Replace(css, ""), "");

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@":root[^{]*\{[^{}]*\}")]
    private static partial Regex VariableBlock();
}

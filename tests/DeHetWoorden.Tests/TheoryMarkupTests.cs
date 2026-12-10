using DeHetWoorden.Client.Theory;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests;

public class TheoryMarkupTests
{
    [Fact]
    public void Text_HasBoldParts_AndRefersToDutchFragments()
    {
        var segments = TheoryMarkup.Text("**Always {0}.** Then {1}");

        Assert.Equal(
            [
                new Segment(SegmentKind.Text, "Always ", true),
                new Segment(SegmentKind.Dutch, "", true, 0),
                new Segment(SegmentKind.Text, ".", true),
                new Segment(SegmentKind.Text, " Then ", false),
                new Segment(SegmentKind.Dutch, "", false, 1),
            ],
            segments);
    }

    [Fact]
    public void Dutch_MarksArticles_AsWritten()
    {
        var segments = TheoryMarkup.Dutch("{De} stoel en een **groot** {het} boek");

        Assert.Equal(SegmentKind.Article, segments[0].Kind);
        Assert.Equal("De", segments[0].Text);
        Assert.Equal(Article.De, segments[0].ArticleValue);
        Assert.Contains(new Segment(SegmentKind.Text, "groot", true), segments);
        Assert.Equal(Article.Het, segments.Last(s => s.Kind == SegmentKind.Article).ArticleValue);
    }

    [Theory]
    [InlineData("**bold without end")]
    [InlineData("a {0 without end")]
    [InlineData("an end } without start")]
    [InlineData("an unknown {name}")]
    public void Text_RejectsBrokenMarkup(string text) => Assert.Throws<FormatException>(() => TheoryMarkup.Text(text));

    [Theory]
    [InlineData("{0} is not Dutch markup")]
    [InlineData("{den} is not an article")]
    public void Dutch_RejectsUnknownBraces(string text) => Assert.Throws<FormatException>(() => TheoryMarkup.Dutch(text));
}

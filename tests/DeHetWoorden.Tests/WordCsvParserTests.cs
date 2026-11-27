using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests;

public class WordCsvParserTests
{
    private const string Header = "text;article;translation;example;topic;rule\n";

    [Fact]
    public void Parse_ReadsAllColumns()
    {
        var words = WordCsvParser.Parse(Header + "meisje;het;girl;Het meisje lacht.;familie;-je");

        var word = Assert.Single(words);
        Assert.Equal("meisje", word.Text);
        Assert.Equal(Article.Het, word.Article);
        Assert.Equal("girl", word.Translation);
        Assert.Equal("Het meisje lacht.", word.Example);
        Assert.Equal("familie", word.Topic);
        Assert.Equal("-je", word.RuleTag);
        Assert.Equal("het meisje", word.WithArticle);
    }

    [Fact]
    public void Parse_TreatsEmptyOptionalColumnsAsNull()
    {
        var word = Assert.Single(WordCsvParser.Parse(Header + "stoel;de;chair;;huis;"));

        Assert.Null(word.Example);
        Assert.Null(word.RuleTag);
    }

    [Fact]
    public void Parse_SkipsEmptyAndCommentLines() =>
        Assert.Single(WordCsvParser.Parse(Header + "\n# comment\nhuis;het;house\n"));

    [Fact]
    public void Parse_ThrowsOnUnknownArticle() =>
        Assert.Throws<FormatException>(() => WordCsvParser.Parse(Header + "huis;den;house"));
}

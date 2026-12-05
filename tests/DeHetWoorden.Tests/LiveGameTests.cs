using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using static DeHetWoorden.Tests.TestData;

namespace DeHetWoorden.Tests;

public class LiveGameTests
{
    private static readonly Guid Anna = Guid.NewGuid();
    private static readonly Guid Bram = Guid.NewGuid();

    private static LiveGame Game() => new("HET-0001", "token", [Het("huis"), De("deur")], secondsPerWord: 10);

    [Fact]
    public void Join_RejectsTakenNickname_WithSuggestion()
    {
        var game = Game();
        game.Join(Anna, "Anna", 1, Now);

        var result = game.Join(Bram, "anna", 1, Now);

        Assert.False(result.Ok);
        Assert.Equal(ErrorCodes.NicknameTaken, result.Error?.Code);
        Assert.Equal("anna 2", result.Error?.Suggestion);
    }

    [Fact]
    public void Rejoin_KeepsScore()
    {
        var game = Game();
        game.Join(Anna, "Anna", 1, Now);
        game.Start(Now);
        game.Submit(Anna, Article.Het, Now.AddSeconds(3));
        game.Find(Anna)!.Connected = false;

        var result = game.Join(Anna, "whatever", 1, Now.AddSeconds(4));

        Assert.True(result.Ok);
        Assert.Equal("Anna", result.Nickname);
        Assert.Equal(10, game.Find(Anna)!.Score);
    }

    [Fact]
    public void KickedPlayer_CannotRejoin()
    {
        var game = Game();
        var publicId = game.Join(Anna, "Anna", 1, Now).PublicId!.Value;

        Assert.NotNull(game.Kick(publicId));

        Assert.False(game.Join(Anna, "Anna", 1, Now).Ok);
        Assert.Empty(game.Players);
    }

    [Fact]
    public void FullGame_ScoresAndRanksPlayers()
    {
        var game = Game();
        game.Join(Anna, "Anna", 1, Now);
        game.Join(Bram, "Bram", 1, Now);
        game.Start(Now);

        Assert.True(game.Submit(Anna, Article.Het, Now.AddSeconds(1)));  // 10 + 3
        Assert.False(game.Submit(Anna, Article.De, Now.AddSeconds(2)));  // only first answer counts
        Assert.True(game.Submit(Bram, Article.De, Now.AddSeconds(1)));   // wrong
        Assert.True(game.AllAnswered);

        var reveal = game.Reveal();
        Assert.Equal(Article.Het, reveal.Article);
        Assert.Equal(1, reveal.CorrectCount);

        Assert.True(game.Advance(Now.AddSeconds(5)));
        Assert.False(game.Submit(Bram, Article.De, Now.AddSeconds(16))); // time is up
        game.Reveal();
        Assert.False(game.Advance(Now.AddSeconds(20)));

        Assert.Equal(LivePhase.Finished, game.Phase);
        var board = game.Leaderboard();
        Assert.Equal("Anna", board[0].Nickname);
        Assert.Equal(13, board[0].Score);
        Assert.Equal(0, board[1].Score);
        Assert.Equal(1, game.PersonalResult(Anna).Rank);
    }

    [Fact]
    public void Submit_IsRejectedInLobby()
    {
        var game = Game();
        game.Join(Anna, "Anna", 1, Now);

        Assert.False(game.Submit(Anna, Article.Het, Now));
    }
}

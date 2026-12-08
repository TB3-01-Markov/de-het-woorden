using Bunit;
using DeHetWoorden.Client.Pages;
using DeHetWoorden.Client.Services;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Client;

/// <summary>Every screen of a live game on the player's phone, driven by a fake hub connection.</summary>
public class LivePlayScreensTests : ClientTestBase
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();

    private readonly FakeLiveConnection _live = new();

    protected override ILivePlayerConnection NewLiveConnection(IServiceProvider services) => _live;

    [Fact]
    public void Entry_AsksForANickname()
    {
        var page = Open();

        Assert.Contains("HET-1234", page.Find("h1").TextContent, StringComparison.Ordinal);
        Assert.NotNull(page.Find("#nick"));
    }

    [Fact]
    public void Lobby_AfterJoining_ShowsThePlayers()
    {
        var page = Open();

        JoinAs(page, "Anna");

        Assert.Equal("You're in, Anna!", page.Find("h1").TextContent);
        Assert.Equal(["Anna", "Bram"], page.FindAll(".chip").Select(c => c.TextContent));
        Assert.Contains("own", page.Find(".chip").ClassList);
    }

    [Fact]
    public void Question_ShowsTheAnswerButtons()
    {
        var page = Open();
        JoinAs(page, "Anna");

        _live.Events.OnQuestion(Question());

        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll(".answer").Count), Wait);
        Assert.Equal("1 / 10", page.Find(".trainer-top .ltr").TextContent);
    }

    [Fact]
    public void AnswerSent_WaitsForTheOthers()
    {
        var page = Open();
        JoinAs(page, "Anna");
        _live.Events.OnQuestion(Question());
        page.WaitForElement(".answer.het", Wait);

        page.Find(".answer.het").Click();

        page.WaitForAssertion(() => Assert.Contains("Answer sent: het", page.Markup, StringComparison.Ordinal), Wait);
        Assert.Empty(page.FindAll(".answer"));
        Assert.Equal([Article.Het], _live.Submitted);
    }

    [Fact]
    public void WordResult_ShowsTheAnswerAndPoints()
    {
        var page = Open();
        JoinAs(page, "Anna");
        _live.Events.OnQuestion(Question());

        _live.Events.OnReveal(new LiveReveal(0, Article.Het, "het huis", 1, 2, []));
        _live.Events.OnPersonal(new LivePersonalResult(0, Answered: true, Correct: true, Points: 15, Score: 15, Rank: 1, Streak: 1));

        page.WaitForAssertion(() => Assert.Contains("Correct! +15", page.Find(".result-card.ok").TextContent, StringComparison.Ordinal), Wait);
        Assert.Contains("It was het huis", page.Find(".result-card").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void WordResult_WithoutAnAnswer_SaysTooLate()
    {
        var page = Open();
        JoinAs(page, "Anna");
        _live.Events.OnQuestion(Question());

        _live.Events.OnReveal(new LiveReveal(0, Article.Het, "het huis", 0, 0, []));

        page.WaitForAssertion(() => Assert.NotNull(page.Find(".result-card.bad")), Wait);
    }

    [Fact]
    public void Final_ShowsTheRanking_AndAddsThePoints()
    {
        var page = Open();
        JoinAs(page, "Anna");

        _live.Events.OnFinished([Entry(1, Me, "Anna", 120), Entry(2, Other, "Bram", 80)]);

        page.WaitForAssertion(() => Assert.Equal("Game over", page.Find("h1").TextContent), Wait);
        Assert.Contains("You finished #1 with 120 points", page.Markup, StringComparison.Ordinal);
        page.WaitForAssertion(() => Assert.NotNull(page.Find("p.success")), Wait); // points added to own progress
        Assert.Equal(120, Services.GetRequiredService<PlayerStore>().State.TotalScore);
    }

    [Fact]
    public void Kicked_SaysSo()
    {
        var page = Open();
        JoinAs(page, "Anna");

        _live.Events.OnKicked();

        page.WaitForAssertion(() => Assert.Equal("The host removed you from this game.", page.Find("p.error.big").TextContent), Wait);
    }

    [Fact]
    public void UnknownGame_EndsWithAnError()
    {
        _live.JoinResult = LiveJoinResult.Fail(ErrorCodes.GameNotFound);
        var page = Open();

        page.Find("#nick").Change("Anna");
        page.Find("form").Submit();

        page.WaitForAssertion(() => Assert.NotNull(page.Find("p.error.big")), Wait);
        Assert.Empty(page.FindAll("#nick"));
    }

    [Fact]
    public void NoConnection_SaysTheInternetIsNeeded()
    {
        _live.Offline = true;

        var page = Open();

        page.WaitForAssertion(() => Assert.Contains("Live games need the internet", page.Find("p.error.big").TextContent, StringComparison.Ordinal), Wait);
    }

    [Fact]
    public void EventsBeforeJoining_KeepTheForm()
    {
        var page = Open();

        _live.Events.OnQuestion(Question());
        _live.Events.OnReveal(new LiveReveal(0, Article.Het, "het huis", 0, 0, []));

        page.WaitForAssertion(() => Assert.NotNull(page.Find("#nick")), Wait);
        Assert.Empty(page.FindAll(".answer, .result-card"));
    }

    [Fact]
    public void FinalRanking_StaysWhenALateEventArrives()
    {
        var page = Open();
        JoinAs(page, "Anna");
        _live.Events.OnFinished([Entry(1, Me, "Anna", 120)]);
        page.WaitForAssertion(() => Assert.Equal("Game over", page.Find("h1").TextContent), Wait);

        _live.Events.OnQuestion(Question());
        _live.Events.OnReveal(new LiveReveal(0, Article.Het, "het huis", 0, 0, []));

        page.WaitForAssertion(() => Assert.Equal("Game over", page.Find("h1").TextContent), Wait);
        Assert.Empty(page.FindAll(".answer, .result-card"));
    }

    private IRenderedComponent<LivePlay> Open()
    {
        var page = Render<LivePlay>(p => p.Add(c => c.Code, "HET-1234"));
        page.WaitForAssertion(() => Assert.NotNull(_live.Events ?? (object?)_live.OfflineTried), Wait);
        return page;
    }

    private void JoinAs(IRenderedComponent<LivePlay> page, string nickname)
    {
        _live.JoinResult = LiveJoinResult.Success(nickname, Me, State());
        page.Find("#nick").Change(nickname);
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("#nick")), Wait);
    }

    private static LiveState State() => new("HET-1234", "Lobby", 10,
        [new LivePlayer(Me, "Anna", 1, 0, true), new LivePlayer(Other, "Bram", 1, 0, true)], null, null, null);

    private static LiveQuestion Question() => new(0, 10, "huis", 10, 10, 0, 2);

    private static LeaderboardEntry Entry(int rank, Guid id, string nickname, int score) =>
        new(rank, id, nickname, 1, score, score / 10, 1000, true);

    /// <summary>Stands in for the SignalR hub: the test raises its events and sees what the page sends.</summary>
    private sealed class FakeLiveConnection : ILivePlayerConnection
    {
        public ILivePlayerEvents Events { get; private set; } = null!;
        public LiveJoinResult JoinResult { get; set; } = LiveJoinResult.Fail(ErrorCodes.GameNotFound);
        public List<Article> Submitted { get; } = [];
        public bool Offline { get; set; }
        public object? OfflineTried { get; private set; }

        public Task StartAsync(ILivePlayerEvents events)
        {
            if (Offline)
            {
                OfflineTried = new object();
                throw new HttpRequestException("No server in this test.");
            }

            Events = events;
            return Task.CompletedTask;
        }

        public Task<LiveJoinResult> JoinAsync(string code, Guid playerId, string nickname, int statusLevel) => Task.FromResult(JoinResult);

        public Task<bool> SubmitAsync(string code, Article article)
        {
            Submitted.Add(article);
            return Task.FromResult(true);
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

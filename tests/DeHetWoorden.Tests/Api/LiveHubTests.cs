using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace DeHetWoorden.Tests.Api;

public class LiveHubTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HubConnection Connect() =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "hubs/live"), o =>
            {
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                o.Transports = HttpTransportType.LongPolling;
            })
            .Build();

    [Fact]
    public async Task LiveGame_JoinStartAnswerReveal()
    {
        var http = factory.CreateClient();
        var created = await (await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 5)))
            .Content.ReadFromJsonAsync<CreateLiveResponse>();
        var words = (await http.GetFromJsonAsync<List<WordDto>>("/api/words"))!.ToDictionary(w => w.Text, w => w.Article);

        await using var host = Connect();
        await using var player = Connect();
        var question = new TaskCompletionSource<LiveQuestion>();
        var reveal = new TaskCompletionSource<LiveReveal>();
        var personal = new TaskCompletionSource<LivePersonalResult>();
        player.On<LiveQuestion?>(LiveEvents.Question, q => { if (q is not null) question.TrySetResult(q); });
        host.On<LiveReveal>(LiveEvents.Reveal, r => reveal.TrySetResult(r));
        player.On<LivePersonalResult>(LiveEvents.Personal, p => personal.TrySetResult(p));
        await host.StartAsync();
        await player.StartAsync();

        await host.InvokeAsync<LiveState>(LiveHubMethods.JoinAsHost, created!.Code, created.HostToken);
        var join = await player.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, created.Code, Guid.NewGuid(), "Anna", 1);
        Assert.True(join.Ok);

        var notHost = await Assert.ThrowsAsync<HubException>(() => player.InvokeAsync(LiveHubMethods.Start, created.Code, "wrong-token"));
        Assert.EndsWith(ErrorCodes.HostOnly, notHost.Message); // the client translates by this code
        await host.InvokeAsync(LiveHubMethods.Start, created.Code, created.HostToken);

        var q = await question.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(await player.InvokeAsync<bool>(LiveHubMethods.Submit, created.Code, words[q.Text]));
        Assert.False(await player.InvokeAsync<bool>(LiveHubMethods.Submit, created.Code, words[q.Text])); // only once

        var r = await reveal.Task.WaitAsync(TimeSpan.FromSeconds(10)); // everyone answered → reveal right away
        var p = await personal.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(words[q.Text], r.Article);
        Assert.Equal(1, r.CorrectCount);
        Assert.True(p.Correct);
        Assert.Equal(1, p.Rank);
        Assert.True(p.Score >= 10);
        Assert.Equal(join.PublicId, r.Top[0].PublicId);
    }

    [Fact]
    public async Task HostCanKickPlayer()
    {
        var http = factory.CreateClient();
        var created = await (await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 5)))
            .Content.ReadFromJsonAsync<CreateLiveResponse>();
        await using var host = Connect();
        await using var player = Connect();
        var kicked = new TaskCompletionSource();
        player.On(LiveEvents.Kicked, () => kicked.TrySetResult());
        await host.StartAsync();
        await player.StartAsync();
        await host.InvokeAsync<LiveState>(LiveHubMethods.JoinAsHost, created!.Code, created.HostToken);
        var playerId = Guid.NewGuid();
        var join = await player.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, created.Code, playerId, "Troll", 1);

        await host.InvokeAsync(LiveHubMethods.Kick, created.Code, created.HostToken, join.PublicId!.Value);
        await kicked.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var again = await player.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, created.Code, playerId, "Troll", 1);

        Assert.False(again.Ok);
    }

    [Fact]
    public async Task OrganizerCalls_ReturnErrorsAsResults()
    {
        var http = factory.CreateClient();
        var created = await (await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 5)))
            .Content.ReadFromJsonAsync<CreateLiveResponse>();
        await using var host = Connect();
        await using var player = Connect();
        var kicked = new TaskCompletionSource();
        player.On(LiveEvents.Kicked, () => kicked.TrySetResult());
        await host.StartAsync();
        await player.StartAsync();

        var unknown = await host.InvokeAsync<LiveHostResult>(LiveHubMethods.HostJoin, "NOPE-000", created!.HostToken);
        var wrongToken = await host.InvokeAsync<LiveHostResult>(LiveHubMethods.HostJoin, created.Code, "wrong-token");
        var joined = await host.InvokeAsync<LiveHostResult>(LiveHubMethods.HostJoin, created.Code, created.HostToken);
        var empty = await host.InvokeAsync<LiveHostResult>(LiveHubMethods.HostStart, created.Code, created.HostToken);

        Assert.Equal(ErrorCodes.GameNotFound, unknown.Error?.Code);
        Assert.Equal(ErrorCodes.HostOnly, wrongToken.Error?.Code);
        Assert.True(joined.Ok);
        Assert.Equal(created.Code, joined.State?.Code);
        Assert.Equal(ErrorCodes.NoPlayers, empty.Error?.Code);

        var playerId = Guid.NewGuid();
        var join = await player.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, created.Code, playerId, "Troll", 1);
        var notHostKick = await player.InvokeAsync<LiveHostResult>(LiveHubMethods.HostKick, created.Code, "wrong-token", join.PublicId!.Value);
        var kick = await host.InvokeAsync<LiveHostResult>(LiveHubMethods.HostKick, created.Code, created.HostToken, join.PublicId!.Value);
        await kicked.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(ErrorCodes.HostOnly, notHostKick.Error?.Code);
        Assert.True(kick.Ok);

        await player.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, created.Code, Guid.NewGuid(), "Anna", 1);
        var started = await host.InvokeAsync<LiveHostResult>(LiveHubMethods.HostStart, created.Code, created.HostToken);
        var again = await host.InvokeAsync<LiveHostResult>(LiveHubMethods.HostStart, created.Code, created.HostToken);

        Assert.True(started.Ok);
        Assert.Equal(ErrorCodes.GameStarted, again.Error?.Code);
    }

    [Fact]
    public async Task OldOrganizerCalls_StillReportTheCodeInTheExceptionText()
    {
        // Clients cached before 2026-12 call JoinAsHost / Start / Kick and read the code from the message.
        var http = factory.CreateClient();
        var created = await (await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 5)))
            .Content.ReadFromJsonAsync<CreateLiveResponse>();
        await using var host = Connect();
        await host.StartAsync();

        var join = await Assert.ThrowsAsync<HubException>(() => host.InvokeAsync<LiveState>(LiveHubMethods.JoinAsHost, created!.Code, "wrong-token"));
        var state = await host.InvokeAsync<LiveState>(LiveHubMethods.JoinAsHost, created!.Code, created.HostToken);
        var start = await Assert.ThrowsAsync<HubException>(() => host.InvokeAsync(LiveHubMethods.Start, created.Code, created.HostToken));
        var kick = await Assert.ThrowsAsync<HubException>(() => host.InvokeAsync(LiveHubMethods.Kick, created.Code, "wrong-token", Guid.NewGuid()));

        Assert.EndsWith(ErrorCodes.HostOnly, join.Message);
        Assert.Equal(created.Code, state.Code);
        Assert.EndsWith(ErrorCodes.NoPlayers, start.Message);
        Assert.EndsWith(ErrorCodes.HostOnly, kick.Message);
    }

    [Theory]
    [InlineData(LiveHubMethods.HostJoin)]
    [InlineData(LiveHubMethods.JoinAsHost)] // an organizer with an older cached client
    public async Task AnswerCount_GoesToTheOrganizerOnly(string hostJoin)
    {
        var http = factory.CreateClient();
        var words = (await http.GetFromJsonAsync<List<WordDto>>("/api/words"))!.ToDictionary(w => w.Text, w => w.Article);
        var created = await (await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 30)))
            .Content.ReadFromJsonAsync<CreateLiveResponse>();
        await using var host = Connect();
        await using var answering = Connect();
        await using var waiting = Connect();
        var hostCount = new TaskCompletionSource<int>();
        var playerCounts = 0;
        var question = new TaskCompletionSource<LiveQuestion>();
        host.On<int, int>(LiveEvents.AnswerCount, (n, _) => hostCount.TrySetResult(n));
        answering.On<int, int>(LiveEvents.AnswerCount, (_, _) => Interlocked.Increment(ref playerCounts));
        waiting.On<int, int>(LiveEvents.AnswerCount, (_, _) => Interlocked.Increment(ref playerCounts));
        answering.On<LiveQuestion?>(LiveEvents.Question, q => { if (q is not null) question.TrySetResult(q); });
        await Task.WhenAll(host.StartAsync(), answering.StartAsync(), waiting.StartAsync());

        if (hostJoin == LiveHubMethods.HostJoin)
            Assert.True((await host.InvokeAsync<LiveHostResult>(hostJoin, created!.Code, created.HostToken)).Ok);
        else
            await host.InvokeAsync<LiveState>(hostJoin, created!.Code, created.HostToken);
        await answering.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, created.Code, Guid.NewGuid(), "Anna", 1);
        await waiting.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, created.Code, Guid.NewGuid(), "Bram", 1);
        await host.InvokeAsync<LiveHostResult>(LiveHubMethods.HostStart, created.Code, created.HostToken);
        var q = await question.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(await answering.InvokeAsync<bool>(LiveHubMethods.Submit, created.Code, words[q.Text]));

        Assert.Equal(1, await hostCount.Task.WaitAsync(TimeSpan.FromSeconds(10)));
        await Task.Delay(300); // a message to a player would have arrived by now
        Assert.Equal(0, playerCounts);
    }
}

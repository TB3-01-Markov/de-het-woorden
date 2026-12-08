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
}

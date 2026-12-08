using System.Collections.Concurrent;
using System.Net.Http.Json;
using DeHetWoorden.Api.Live;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace DeHetWoorden.Tests.Api;

/// <summary>A whole live game on the test clock: time-outs, reveal pauses, next words and the final ranking.</summary>
public class LiveGameClockTests(TimedApiFactory factory) : IClassFixture<TimedApiFactory>
{
    [Fact]
    public async Task LiveGame_RunsToTheEnd_WithoutWaitingRealTime()
    {
        var http = factory.CreateClient();
        var created = (await (await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 5)))
            .Content.ReadFromJsonAsync<CreateLiveResponse>())!;
        var articles = (await http.GetFromJsonAsync<List<WordDto>>("/api/words"))!.ToDictionary(w => w.Text, w => w.Article);

        await using var host = Connect();
        await using var player = Connect();
        var questions = new ConcurrentQueue<LiveQuestion>();
        var reveals = new ConcurrentQueue<LiveReveal>();
        var final = new TaskCompletionSource<List<LeaderboardEntry>>();
        player.On<LiveQuestion?>(LiveEvents.Question, q => { if (q is not null) questions.Enqueue(q); });
        host.On<LiveReveal>(LiveEvents.Reveal, r => reveals.Enqueue(r));
        host.On<List<LeaderboardEntry>>(LiveEvents.Finished, f => final.TrySetResult(f));
        await host.StartAsync();
        await player.StartAsync();
        await host.InvokeAsync<LiveState>(LiveHubMethods.JoinAsHost, created.Code, created.HostToken);
        var join = await player.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, created.Code, Guid.NewGuid(), "Anna", 1);

        await host.InvokeAsync(LiveHubMethods.Start, created.Code, created.HostToken);

        // The first word is answered right away; the other nine run out of time.
        var first = await Until(() => questions.TryPeek(out var q) ? q : null, moveClock: false); // answered at time 0
        Assert.True(await player.InvokeAsync<bool>(LiveHubMethods.Submit, created.Code, articles[first.Text]));

        var ranking = await Until(() => final.Task.IsCompleted ? final.Task.Result : null);

        Assert.Equal(10, questions.Count);
        Assert.Equal(10, reveals.Count);
        Assert.Equal(1, reveals.First().CorrectCount);
        Assert.All(reveals.Skip(1), r => Assert.Equal(0, r.CorrectCount));
        var anna = Assert.Single(ranking);
        Assert.Equal(join.PublicId, anna.PublicId);
        Assert.Equal(15, anna.Score); // answered at once: 10 points + full speed bonus
    }

    /// <summary>
    /// Moves the test clock forward in small steps (as real time would pass) until the condition holds.
    /// Small steps matter: each timer of the game is created only after the previous one fired.
    /// With moveClock: false it only waits (for messages that need no time to pass).
    /// </summary>
    private async Task<T> Until<T>(Func<T?> condition, bool moveClock = true) where T : class
    {
        var deadline = DateTime.UtcNow.AddSeconds(30); // real time, only a safety net
        while (DateTime.UtcNow < deadline)
        {
            if (condition() is { } result) return result;
            if (moveClock) factory.Clock.Advance(TimeSpan.FromMilliseconds(500));
            await Task.Delay(15);
        }

        throw new TimeoutException("The live game did not get there.");
    }

    private HubConnection Connect() =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "hubs/live"), o =>
            {
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                o.Transports = HttpTransportType.LongPolling;
            })
            .Build();
}

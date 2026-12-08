using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace DeHetWoorden.Client.Services;

/// <summary>The live-game events the player page listens to (it does not show the answer counter).</summary>
public interface ILivePlayerEvents
{
    Task OnState(LiveState state);

    Task OnQuestion(LiveQuestion? question);

    Task OnReveal(LiveReveal reveal);

    Task OnPersonal(LivePersonalResult result);

    Task OnFinished(IReadOnlyList<LeaderboardEntry> final);

    Task OnKicked();

    /// <summary>The connection came back after a short loss.</summary>
    Task OnReconnected();
}

/// <summary>The live-game hub as the player page uses it: SignalR in the app, a fake in page tests.</summary>
public interface ILivePlayerConnection : IAsyncDisposable
{
    /// <summary>Connects and passes the hub's events to <paramref name="events"/>. Throws when there is no connection.</summary>
    Task StartAsync(ILivePlayerEvents events);

    Task<LiveJoinResult> JoinAsync(string code, Guid playerId, string nickname, int statusLevel);

    Task<bool> SubmitAsync(string code, Article article);
}

/// <inheritdoc cref="ILivePlayerConnection"/>
public sealed class SignalRLivePlayerConnection(NavigationManager nav) : ILivePlayerConnection
{
    private HubConnection? _hub;

    private HubConnection Hub => _hub ?? throw new InvalidOperationException("Call StartAsync first.");

    public Task StartAsync(ILivePlayerEvents events)
    {
        _hub = LiveConnection.Create(nav);
        _hub.On<LiveState>(LiveEvents.State, events.OnState);
        _hub.On<LiveQuestion?>(LiveEvents.Question, events.OnQuestion);
        _hub.On<LiveReveal>(LiveEvents.Reveal, events.OnReveal);
        _hub.On<LivePersonalResult>(LiveEvents.Personal, events.OnPersonal);
        _hub.On<List<LeaderboardEntry>>(LiveEvents.Finished, final => events.OnFinished(final));
        _hub.On(LiveEvents.Kicked, events.OnKicked);
        _hub.Reconnected += _ => events.OnReconnected();
        return _hub.StartAsync();
    }

    public Task<LiveJoinResult> JoinAsync(string code, Guid playerId, string nickname, int statusLevel) =>
        Hub.InvokeAsync<LiveJoinResult>(LiveHubMethods.JoinAsPlayer, code, playerId, nickname, statusLevel);

    public Task<bool> SubmitAsync(string code, Article article) => Hub.InvokeAsync<bool>(LiveHubMethods.Submit, code, article);

    public async ValueTask DisposeAsync()
    {
        if (_hub is not null) await _hub.DisposeAsync();
    }
}

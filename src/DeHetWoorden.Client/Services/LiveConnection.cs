using DeHetWoorden.Core.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace DeHetWoorden.Client.Services;

/// <summary>What the host page and the player page of a live game share.</summary>
public static class LiveConnection
{
    /// <summary>The SignalR connection to the live-game hub; it reconnects by itself after a short loss.</summary>
    public static HubConnection Create(NavigationManager nav) =>
        new HubConnectionBuilder().WithUrl(nav.ToAbsoluteUri(Protocol.LiveHubPath)).WithAutomaticReconnect().Build();
}

/// <summary>Redraws a page four times a second while <paramref name="running"/> is true, e.g. a question's countdown.</summary>
public sealed class CountdownTicker(Func<bool> running, Func<Task> redraw) : IDisposable
{
    private readonly Timer _timer = new(_ =>
    {
        if (running())
        {
            _ = redraw();
        }
    }, null, 250, 250);

    public void Dispose() => _timer.Dispose();
}

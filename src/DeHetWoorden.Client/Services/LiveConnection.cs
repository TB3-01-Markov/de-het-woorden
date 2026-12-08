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

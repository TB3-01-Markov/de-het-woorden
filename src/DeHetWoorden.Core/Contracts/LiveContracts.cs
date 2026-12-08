using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Core.Contracts;

/// <summary>
/// What the server sends to live-game clients (SignalR). The method names are the event names,
/// so the server cannot send an event the clients do not know.
/// </summary>
public interface ILiveClient
{
    Task State(LiveState state);

    Task Question(LiveQuestion? question);

    Task AnswerCount(int answered, int players);

    Task Reveal(LiveReveal reveal);

    Task Personal(LivePersonalResult result);

    Task Finished(IReadOnlyList<LeaderboardEntry> final);

    Task Kicked();
}

/// <summary>
/// What clients may call on the live-game hub. The server's hub implements this interface,
/// so renaming a method breaks the build instead of the game.
/// </summary>
public interface ILiveHub
{
    /// <summary>The organizer joins: the game's state, or an error (game_not_found, host_only).</summary>
    Task<LiveHostResult> HostJoin(string code, string hostToken);

    /// <summary>The organizer starts the game, or gets an error (host_only, game_started, no_players).</summary>
    Task<LiveHostResult> HostStart(string code, string hostToken);

    /// <summary>The organizer removes a player, or gets an error (game_not_found, host_only).</summary>
    Task<LiveHostResult> HostKick(string code, string hostToken, Guid publicId);

    Task<LiveJoinResult> JoinAsPlayer(string code, Guid playerId, string nickname, int statusLevel);

    Task<bool> Submit(string code, Article article);

    // Older clients, still cached on devices, call these three; they report an error as HubException text
    // that holds the error code. Remove after 2027-03-01.

    Task<LiveState> JoinAsHost(string code, string hostToken);

    Task Start(string code, string hostToken);

    Task Kick(string code, string hostToken, Guid publicId);
}

/// <summary>Event names (server → client) for <c>HubConnection.On</c>, taken from <see cref="ILiveClient"/>.</summary>
public static class LiveEvents
{
    public const string State = nameof(ILiveClient.State);
    public const string Question = nameof(ILiveClient.Question);
    public const string AnswerCount = nameof(ILiveClient.AnswerCount);
    public const string Reveal = nameof(ILiveClient.Reveal);
    public const string Personal = nameof(ILiveClient.Personal);
    public const string Finished = nameof(ILiveClient.Finished);
    public const string Kicked = nameof(ILiveClient.Kicked);
}

/// <summary>Hub method names (client → server) for <c>HubConnection.InvokeAsync</c>, taken from <see cref="ILiveHub"/>.</summary>
public static class LiveHubMethods
{
    public const string HostJoin = nameof(ILiveHub.HostJoin);
    public const string HostStart = nameof(ILiveHub.HostStart);
    public const string HostKick = nameof(ILiveHub.HostKick);
    public const string JoinAsPlayer = nameof(ILiveHub.JoinAsPlayer);
    public const string Submit = nameof(ILiveHub.Submit);

    // Older clients only (see ILiveHub). Remove after 2027-03-01.
    public const string JoinAsHost = nameof(ILiveHub.JoinAsHost);
    public const string Start = nameof(ILiveHub.Start);
    public const string Kick = nameof(ILiveHub.Kick);
}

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
    Task<LiveState> JoinAsHost(string code, string hostToken);

    Task<LiveJoinResult> JoinAsPlayer(string code, Guid playerId, string nickname, int statusLevel);

    Task Start(string code, string hostToken);

    Task Kick(string code, string hostToken, Guid publicId);

    Task<bool> Submit(string code, Article article);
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
    public const string JoinAsHost = nameof(ILiveHub.JoinAsHost);
    public const string JoinAsPlayer = nameof(ILiveHub.JoinAsPlayer);
    public const string Start = nameof(ILiveHub.Start);
    public const string Kick = nameof(ILiveHub.Kick);
    public const string Submit = nameof(ILiveHub.Submit);
}

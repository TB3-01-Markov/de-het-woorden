using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.SignalR;

namespace DeHetWoorden.Api.Live;

/// <summary>SignalR hub for live games. The host drives the game; players only join and answer.</summary>
public sealed class LiveHub(LiveGameService games) : Hub<ILiveClient>, ILiveHub
{
    public async Task<LiveHostResult> HostJoin(string code, string hostToken)
    {
        var joined = games.JoinAsHost(Context.ConnectionId, code, hostToken);
        if (joined.Error is { } error) return LiveHostResult.Fail(error);

        // Old clients join through JoinAsHost, which comes here too, so they get the counter as well.
        await Groups.AddToGroupAsync(Context.ConnectionId, LiveGameService.RoomGroup(joined.Value!.Code));
        await Groups.AddToGroupAsync(Context.ConnectionId, LiveGameService.HostGroup(joined.Value.Code));
        return LiveHostResult.Success(joined.Value);
    }

    public async Task<LiveHostResult> HostStart(string code, string hostToken) => Result(await games.StartAsync(code, hostToken));

    public async Task<LiveHostResult> HostKick(string code, string hostToken, Guid publicId) =>
        Result(await games.KickAsync(code, hostToken, publicId));

    public async Task<LiveJoinResult> JoinAsPlayer(string code, Guid playerId, string nickname, int statusLevel)
    {
        var result = games.JoinAsPlayer(Context.ConnectionId, code, playerId, nickname, statusLevel);
        if (result.Ok)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, LiveGameService.RoomGroup(code));
            await games.BroadcastStateAsync(games.Find(code)!);
        }

        return result;
    }

    /// <summary>The player is taken from the connection, so nobody can answer for someone else.</summary>
    public Task<bool> Submit(string code, Article article) => games.SubmitAsync(Context.ConnectionId, code, article);

    // Older clients (see ILiveHub): the same work, but an error is thrown as HubException with the code
    // as its message, as before. Remove after 2027-03-01.

    public async Task<LiveState> JoinAsHost(string code, string hostToken) => OrThrow(await HostJoin(code, hostToken)).State!;

    public async Task Start(string code, string hostToken) => OrThrow(await HostStart(code, hostToken));

    public async Task Kick(string code, string hostToken, Guid publicId) => OrThrow(await HostKick(code, hostToken, publicId));

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await games.DisconnectedAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    private static LiveHostResult Result(Outcome<bool> outcome) =>
        outcome.Error is { } error ? LiveHostResult.Fail(error) : LiveHostResult.Success();

    private static LiveHostResult OrThrow(LiveHostResult result) =>
        result.Error is { } error ? throw new HubException(error.Code) : result;
}

using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.SignalR;

namespace DeHetWoorden.Api.Live;

/// <summary>SignalR hub for live games. The host drives the game; players only join and answer.</summary>
public sealed class LiveHub(LiveGameService games) : Hub<ILiveClient>, ILiveHub
{
    public async Task<LiveState> JoinAsHost(string code, string hostToken)
    {
        var state = games.JoinAsHost(Context.ConnectionId, code, hostToken);
        await Groups.AddToGroupAsync(Context.ConnectionId, LiveGameService.RoomGroup(state.Code));
        return state;
    }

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

    public Task Start(string code, string hostToken) => games.StartAsync(code, hostToken);

    public Task Kick(string code, string hostToken, Guid publicId) => games.KickAsync(code, hostToken, publicId);

    /// <summary>The player is taken from the connection, so nobody can answer for someone else.</summary>
    public Task<bool> Submit(string code, Article article) => games.SubmitAsync(Context.ConnectionId, code, article);

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await games.DisconnectedAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}

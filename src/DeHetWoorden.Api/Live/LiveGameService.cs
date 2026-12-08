using System.Collections.Concurrent;
using System.Security.Cryptography;
using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.SignalR;

namespace DeHetWoorden.Api.Live;

/// <summary>
/// Keeps live games in memory and runs their timers. Every change to a <see cref="LiveGame"/>
/// happens under a lock on that game; broadcasts happen outside the lock.
/// Timers use the <see cref="TimeProvider"/>, so tests can run a whole game on a test clock,
/// and they stop when the application stops.
/// </summary>
public sealed partial class LiveGameService(
    IHubContext<LiveHub> hub, TimeProvider clock, RateLimitOptions limits, IHostApplicationLifetime lifetime, ILogger<LiveGameService> logger)
{
    public static readonly TimeSpan RevealDuration = TimeSpan.FromSeconds(4);
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(6);
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(200);

    private readonly ConcurrentDictionary<string, LiveGame> _games = new(StringComparer.OrdinalIgnoreCase);

    // connectionId → (game code, private player id); null player id = host connection.
    private readonly ConcurrentDictionary<string, (string Code, Guid? PlayerId)> _connections = new();

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public static string RoomGroup(string code) => "live:" + code.ToUpperInvariant();

    /// <returns>The new game, or null when the limit of games running at the same time is reached.</returns>
    public CreateLiveResponse? Create(IReadOnlyList<Word> words, int secondsPerWord)
    {
        RemoveOldGames();
        if (_games.Values.Count(g => g.Phase != LivePhase.Finished) >= limits.MaxLiveGames)
        {
            return null;
        }

        var code = RoomCodes.Generate(Random.Shared, c => _games.ContainsKey(c));
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        _games[code] = new LiveGame(code, token, words, secondsPerWord) { CreatedAt = Now };
        return new CreateLiveResponse(code, token);
    }

    public LiveGame? Find(string code) => _games.GetValueOrDefault(RoomCodes.Normalize(code));

    public LiveState JoinAsHost(string connectionId, string code, string hostToken)
    {
        var game = RequireHost(code, hostToken);
        _connections[connectionId] = (game.Code, null);
        lock (game) return game.Snapshot(Now);
    }

    public LiveJoinResult JoinAsPlayer(string connectionId, string code, Guid playerId, string nickname, int statusLevel)
    {
        var game = Find(code);
        if (game is null)
        {
            return LiveJoinResult.Fail(ErrorCodes.GameNotFound);
        }

        LiveJoinResult result;
        lock (game) result = game.Join(playerId, nickname, statusLevel, Now);
        if (result.Ok)
        {
            _connections[connectionId] = (game.Code, playerId);
        }

        return result;
    }

    public async Task StartAsync(string code, string hostToken)
    {
        var game = RequireHost(code, hostToken);
        lock (game)
        {
            if (game.Phase != LivePhase.Lobby) throw new HubException(ErrorCodes.GameStarted);
            if (game.Players.Count == 0) throw new HubException(ErrorCodes.NoPlayers);
            game.Start(Now);
        }

        await BroadcastQuestionAsync(game);
        _ = Task.Run(() => RunAsync(game, lifetime.ApplicationStopping));
    }

    public async Task<bool> SubmitAsync(string connectionId, string code, Article article)
    {
        if (!_connections.TryGetValue(connectionId, out var c) || c.PlayerId is null || !string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var game = Find(code);
        if (game is null) return false;

        bool accepted;
        int count, total;
        lock (game)
        {
            accepted = game.Submit(c.PlayerId.Value, article, Now);
            count = game.AnswerCount;
            total = game.Players.Count;
        }

        if (accepted)
        {
            await hub.Clients.Group(RoomGroup(game.Code)).SendAsync(LiveEvents.AnswerCount, count, total);
        }

        return accepted;
    }

    public async Task KickAsync(string code, string hostToken, Guid publicId)
    {
        var game = RequireHost(code, hostToken);
        LiveParticipant? removed;
        LiveState state;
        lock (game)
        {
            removed = game.Kick(publicId);
            state = game.Snapshot(Now);
        }

        if (removed is null) return;

        foreach (var (connectionId, _) in _connections.Where(x => x.Value.Code == game.Code && x.Value.PlayerId == removed.PlayerId).ToList())
        {
            _connections.TryRemove(connectionId, out _);
            await hub.Clients.Client(connectionId).SendAsync(LiveEvents.Kicked);
            await hub.Groups.RemoveFromGroupAsync(connectionId, RoomGroup(game.Code));
        }

        await hub.Clients.Group(RoomGroup(game.Code)).SendAsync(LiveEvents.State, state);
    }

    public async Task DisconnectedAsync(string connectionId)
    {
        if (!_connections.TryRemove(connectionId, out var c) || c.PlayerId is null) return;
        var game = Find(c.Code);
        if (game is null) return;

        LiveState state;
        lock (game)
        {
            var p = game.Find(c.PlayerId.Value);
            if (p is null) return;
            p.Connected = _connections.Values.Any(x => x.Code == c.Code && x.PlayerId == c.PlayerId);
            state = game.Snapshot(Now);
        }

        await hub.Clients.Group(RoomGroup(game.Code)).SendAsync(LiveEvents.State, state);
    }

    public Task BroadcastStateAsync(LiveGame game)
    {
        LiveState state;
        lock (game) state = game.Snapshot(Now);
        return hub.Clients.Group(RoomGroup(game.Code)).SendAsync(LiveEvents.State, state);
    }

    private async Task RunAsync(LiveGame game, CancellationToken stopping)
    {
        try
        {
            while (true)
            {
                // Wait until time is up or every connected player has answered.
                while (true)
                {
                    await Task.Delay(Tick, clock, stopping);
                    lock (game)
                    {
                        if (game.IsTimeUp(Now) || game.AllAnswered) break;
                    }
                }

                LiveReveal reveal;
                List<(Guid PlayerId, LivePersonalResult Result)> personal;
                lock (game)
                {
                    reveal = game.Reveal();
                    personal = game.Players.Select(p => (p.PlayerId, game.PersonalResult(p.PlayerId))).ToList();
                }

                await hub.Clients.Group(RoomGroup(game.Code)).SendAsync(LiveEvents.Reveal, reveal, stopping);
                foreach (var (playerId, result) in personal)
                {
                    foreach (var connectionId in ConnectionsOf(game.Code, playerId))
                    {
                        await hub.Clients.Client(connectionId).SendAsync(LiveEvents.Personal, result, stopping);
                    }
                }

                await Task.Delay(RevealDuration, clock, stopping);

                bool more;
                lock (game) more = game.Advance(Now);
                if (!more)
                {
                    IReadOnlyList<LeaderboardEntry> final;
                    lock (game) final = game.Leaderboard();
                    await hub.Clients.Group(RoomGroup(game.Code)).SendAsync(LiveEvents.Finished, final, stopping);
                    return;
                }

                await BroadcastQuestionAsync(game);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // The application is shutting down.
        }
        catch (Exception ex)
        {
            LogGameStopped(logger, ex, game.Code);
        }
    }

    private Task BroadcastQuestionAsync(LiveGame game)
    {
        LiveQuestion? question;
        lock (game) question = game.Question(Now);
        return hub.Clients.Group(RoomGroup(game.Code)).SendAsync(LiveEvents.Question, question);
    }

    private List<string> ConnectionsOf(string code, Guid playerId) =>
        _connections.Where(x => x.Value.Code == code && x.Value.PlayerId == playerId).Select(x => x.Key).ToList();

    private LiveGame RequireHost(string code, string hostToken)
    {
        var game = Find(code) ?? throw new HubException(ErrorCodes.GameNotFound);
        if (!CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(game.HostToken), System.Text.Encoding.UTF8.GetBytes(hostToken ?? "")))
        {
            throw new HubException(ErrorCodes.HostOnly);
        }

        return game;
    }

    private void RemoveOldGames()
    {
        foreach (var (code, game) in _games)
        {
            if (Now - game.CreatedAt > MaxAge)
            {
                _games.TryRemove(code, out _);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Live game {Code} stopped")]
    private static partial void LogGameStopped(ILogger logger, Exception exception, string code);
}

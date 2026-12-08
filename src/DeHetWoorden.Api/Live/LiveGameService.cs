using System.Collections.Concurrent;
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
    IHubContext<LiveHub, ILiveClient> hub, TimeProvider clock, RateLimitOptions limits, IHostApplicationLifetime lifetime, ILogger<LiveGameService> logger)
{
    public static readonly TimeSpan RevealDuration = TimeSpan.FromSeconds(4);
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(6);
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(200);

    private readonly ConcurrentDictionary<string, LiveGame> _games = new(StringComparer.OrdinalIgnoreCase);

    // connectionId → (game code, private player id); null player id = host connection.
    private readonly ConcurrentDictionary<string, (string Code, Guid? PlayerId)> _connections = new();

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public static string RoomGroup(string code) => "live:" + code.ToUpperInvariant();

    /// <summary>Only the organizer's connections: events players do not show (the answer counter).</summary>
    public static string HostGroup(string code) => "live-host:" + code.ToUpperInvariant();

    /// <returns>The new game, or null when the limit of games running at the same time is reached.</returns>
    public CreateLiveResponse? Create(IReadOnlyList<Word> words, int secondsPerWord)
    {
        RemoveOldGames();
        if (_games.Values.Count(g => g.Phase != LivePhase.Finished) >= limits.MaxLiveGames)
        {
            return null;
        }

        var code = RoomCodes.Generate(Random.Shared, c => _games.ContainsKey(c));
        var (token, tokenHash) = HostTokens.Create();
        _games[code] = new LiveGame(code, tokenHash, words, secondsPerWord) { CreatedAt = Now };
        return new CreateLiveResponse(code, token);
    }

    public LiveGame? Find(string code) => _games.GetValueOrDefault(RoomCodes.Normalize(code));

    public Outcome<LiveState> JoinAsHost(string connectionId, string code, string hostToken)
    {
        var host = RequireHost(code, hostToken);
        if (host.Error is { } error) return error;

        var game = host.Value!;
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

    public async Task<Outcome<bool>> StartAsync(string code, string hostToken)
    {
        var host = RequireHost(code, hostToken);
        if (host.Error is { } error) return error;

        var game = host.Value!;
        lock (game)
        {
            if (game.Phase != LivePhase.Lobby) return ApiError.For(ErrorCodes.GameStarted);
            if (game.Players.Count == 0) return ApiError.For(ErrorCodes.NoPlayers);
            game.Start(Now);
        }

        await BroadcastQuestionAsync(game);
        _ = Task.Run(() => RunAsync(game, lifetime.ApplicationStopping));
        return true;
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
            await hub.Clients.Group(HostGroup(game.Code)).AnswerCount(count, total); // only the organizer shows it
        }

        return accepted;
    }

    public async Task<Outcome<bool>> KickAsync(string code, string hostToken, Guid publicId)
    {
        var host = RequireHost(code, hostToken);
        if (host.Error is { } error) return error;

        var game = host.Value!;
        LiveParticipant? removed;
        LiveState state;
        lock (game)
        {
            removed = game.Kick(publicId);
            state = game.Snapshot(Now);
        }

        if (removed is null) return true; // already gone

        foreach (var (connectionId, _) in _connections.Where(x => x.Value.Code == game.Code && x.Value.PlayerId == removed.PlayerId).ToList())
        {
            _connections.TryRemove(connectionId, out _);
            await hub.Clients.Client(connectionId).Kicked();
            await hub.Groups.RemoveFromGroupAsync(connectionId, RoomGroup(game.Code));
        }

        await hub.Clients.Group(RoomGroup(game.Code)).State(state);
        return true;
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

        await hub.Clients.Group(RoomGroup(game.Code)).State(state);
    }

    public Task BroadcastStateAsync(LiveGame game)
    {
        LiveState state;
        lock (game) state = game.Snapshot(Now);
        return hub.Clients.Group(RoomGroup(game.Code)).State(state);
    }

    /// <summary>One game from the first question to the final ranking: question, answers, result, next question…</summary>
    private async Task RunAsync(LiveGame game, CancellationToken stopping)
    {
        try
        {
            do
            {
                await WaitForAnswersAsync(game, stopping);
                await RevealAsync(game);
                await Task.Delay(RevealDuration, clock, stopping);
            }
            while (await NextQuestionAsync(game));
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

    /// <summary>Waits until the time is up or every connected player has answered (checked every tick).</summary>
    private async Task WaitForAnswersAsync(LiveGame game, CancellationToken stopping)
    {
        do
        {
            await Task.Delay(Tick, clock, stopping);
        }
        while (!IsQuestionOver(game));
    }

    private bool IsQuestionOver(LiveGame game)
    {
        lock (game) return game.IsTimeUp(Now) || game.AllAnswered;
    }

    /// <summary>Shows everyone the right article, and each player their own result.</summary>
    private async Task RevealAsync(LiveGame game)
    {
        LiveReveal reveal;
        List<(Guid PlayerId, LivePersonalResult Result)> personal;
        lock (game)
        {
            reveal = game.Reveal();
            personal = game.Players.Select(p => (p.PlayerId, game.PersonalResult(p.PlayerId))).ToList();
        }

        await hub.Clients.Group(RoomGroup(game.Code)).Reveal(reveal);
        foreach (var (playerId, result) in personal)
        {
            foreach (var connectionId in ConnectionsOf(game.Code, playerId))
            {
                await hub.Clients.Client(connectionId).Personal(result);
            }
        }
    }

    /// <summary>Moves on: the next question for everyone (true), or the final ranking when the words are done (false).</summary>
    private async Task<bool> NextQuestionAsync(LiveGame game)
    {
        bool more;
        lock (game) more = game.Advance(Now);
        if (more)
        {
            await BroadcastQuestionAsync(game);
            return true;
        }

        IReadOnlyList<LeaderboardEntry> final;
        lock (game) final = game.Leaderboard();
        await hub.Clients.Group(RoomGroup(game.Code)).Finished(final);
        return false;
    }

    private Task BroadcastQuestionAsync(LiveGame game)
    {
        LiveQuestion? question;
        lock (game) question = game.Question(Now);
        return hub.Clients.Group(RoomGroup(game.Code)).Question(question);
    }

    private List<string> ConnectionsOf(string code, Guid playerId) =>
        _connections.Where(x => x.Value.Code == code && x.Value.PlayerId == playerId).Select(x => x.Key).ToList();

    private Outcome<LiveGame> RequireHost(string code, string hostToken)
    {
        var game = Find(code);
        if (game is null) return ApiError.For(ErrorCodes.GameNotFound);
        return HostTokens.Matches(hostToken, game.HostTokenHash) ? game : ApiError.For(ErrorCodes.HostOnly);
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

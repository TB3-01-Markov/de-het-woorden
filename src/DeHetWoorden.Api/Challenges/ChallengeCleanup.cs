using DeHetWoorden.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Challenges;

/// <summary>
/// Once a day removes challenges that ended more than <see cref="KeepAfterEnd"/> ago, with their words,
/// participants and answers, so the database does not grow forever. Runs at start-up too.
/// </summary>
public sealed partial class ChallengeCleanup(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ChallengeCleanup> logger)
    : BackgroundService
{
    /// <summary>How long an ended challenge stays: its link still shows the final leaderboard.</summary>
    public static readonly TimeSpan KeepAfterEnd = TimeSpan.FromDays(30);

    private static readonly TimeSpan Every = TimeSpan.FromDays(1);

    /// <summary>Removes the old challenges and returns how many there were.</summary>
    public static async Task<int> RemoveOldAsync(AppDbContext db, DateTime now, CancellationToken cancellationToken = default)
    {
        var cutoff = now - KeepAfterEnd;
        var oldRooms = db.Challenges.Where(r => r.ExpiresAt < cutoff).Select(r => r.Id);
        var oldParticipants = db.Participants.Where(p => oldRooms.Contains(p.RoomId)).Select(p => p.Id);

        // Child rows first: the database would cascade too, but this way it does not depend on it.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Answers.Where(a => oldParticipants.Contains(a.ParticipantId)).ExecuteDeleteAsync(cancellationToken);
        await db.Participants.Where(p => oldRooms.Contains(p.RoomId)).ExecuteDeleteAsync(cancellationToken);
        await db.ChallengeWords.Where(w => oldRooms.Contains(w.RoomId)).ExecuteDeleteAsync(cancellationToken);
        var removed = await db.Challenges.Where(r => r.ExpiresAt < cutoff).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return removed;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (true)
            {
                await RunOnceAsync(stoppingToken);
                await Task.Delay(Every, clock, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The app is stopping.
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var removed = await RemoveOldAsync(db, clock.GetUtcNow().UtcDateTime, stoppingToken);
            if (removed > 0)
            {
                LogRemoved(logger, removed);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A failed clean-up must never stop the app; the next day tries again.
            LogFailed(logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Removed {Count} challenges that ended more than 30 days ago")]
    private static partial void LogRemoved(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Removing old challenges failed")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}

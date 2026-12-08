using System.Globalization;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Player;

namespace DeHetWoorden.Client.Services;

/// <summary>
/// Adds the result of a competition to the player's own progress — once per room — and celebrates
/// a new status or medal. Used by challenges and live games.
/// </summary>
public sealed class CompetitionRewards(PlayerStore store, Celebrations celebrations, AuthService auth)
{
    /// <summary>Challenge codes are reused after a room expires, so the expiry time makes the key unique.</summary>
    public static string ChallengeKey(string code, DateTime expiresAt) =>
        $"c:{code}:{expiresAt.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture)}";

    /// <summary>A live game lives for a few hours, so the day makes the key unique.</summary>
    public static string LiveKey(string code, DateTime day) =>
        $"l:{code}:{day.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}";

    public async Task<CompetitionReward> GiveAsync(string key, LeaderboardEntry mine, bool won)
    {
        var reward = store.State.ApplyCompetitionResult(key, mine.Score, won, DateTime.Now);
        await store.SaveAsync();
        celebrations.Add(reward.LevelUp, reward.NewMedals);
        _ = auth.SyncAsync();
        return reward;
    }
}

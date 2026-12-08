using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Player;

namespace DeHetWoorden.Client.Services;

/// <summary>
/// Adds the result of a competition to the player's own progress — once per room — and celebrates
/// a new status or medal. Used by challenges and live games.
/// </summary>
public sealed class CompetitionRewards(PlayerStore store, Celebrations celebrations, AuthService auth)
{
    public async Task<CompetitionReward> GiveAsync(string key, LeaderboardEntry mine, bool won)
    {
        var reward = store.State.ApplyCompetitionResult(key, mine.Score, won, DateTime.Now);
        await store.SaveAsync();
        celebrations.Add(reward.LevelUp, reward.NewMedals);
        _ = auth.SyncAsync();
        return reward;
    }
}

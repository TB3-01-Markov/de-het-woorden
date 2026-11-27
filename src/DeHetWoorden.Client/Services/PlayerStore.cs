using DeHetWoorden.Core.Player;
using DeHetWoorden.Core.Progress;

namespace DeHetWoorden.Client.Services;

/// <summary>The local player's progress, kept in localStorage (no account needed, US-11).</summary>
public sealed class PlayerStore(Browser browser)
{
    private const string Key = "dhw.player";
    private PlayerState? _state;

    public event Action? Changed;

    public PlayerState State => _state ?? throw new InvalidOperationException("Call LoadAsync first.");

    public async Task<PlayerState> LoadAsync()
    {
        if (_state is not null) return _state;

        var stored = await browser.GetJsonAsync<PlayerState>(Key);
        _state = stored is null ? new PlayerState() : Normalize(stored);
        if (stored is null) await SaveAsync();
        return _state;
    }

    public async Task SaveAsync()
    {
        if (_state is null) return;
        await browser.SetJsonAsync(Key, _state);
        Changed?.Invoke();
    }

    /// <summary>Replaces the local copy (after a sync with the server).</summary>
    public async Task ReplaceAsync(PlayerState state)
    {
        _state = Normalize(state);
        await SaveAsync();
    }

    public async Task SetNicknameAsync(string nickname)
    {
        (await LoadAsync()).Nickname = nickname;
        await SaveAsync();
    }

    // JSON loses the case-insensitive comparers; restore them.
    private static PlayerState Normalize(PlayerState s)
    {
        s.Words = new Dictionary<string, WordProgress>(s.Words ?? [], StringComparer.OrdinalIgnoreCase);
        s.Medals ??= [];
        s.Stats ??= new PlayerStats();
        s.Stats.CorrectByRule = new Dictionary<string, int>(s.Stats.CorrectByRule ?? [], StringComparer.OrdinalIgnoreCase);
        s.Stats.Daily ??= [];
        s.Stats.ScoredRooms = new HashSet<string>(s.Stats.ScoredRooms ?? [], StringComparer.OrdinalIgnoreCase);
        s.Stats.WonRooms = new HashSet<string>(s.Stats.WonRooms ?? [], StringComparer.OrdinalIgnoreCase);
        if (s.PlayerId == Guid.Empty) s.PlayerId = Guid.NewGuid();
        return s;
    }
}

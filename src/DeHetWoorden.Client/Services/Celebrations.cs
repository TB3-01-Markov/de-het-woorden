using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Scoring;

namespace DeHetWoorden.Client.Services;

public abstract record Celebration;
public sealed record LevelUpCelebration(Status Status) : Celebration;
public sealed record MedalCelebration(MedalUnlock Unlock) : Celebration;

/// <summary>Queue of level-ups and medals shown one by one by the Celebration overlay.</summary>
public sealed class Celebrations
{
    private readonly Queue<Celebration> _queue = new();

    public event Action? Changed;

    public Celebration? Current => _queue.Count > 0 ? _queue.Peek() : null;

    public void Add(Status? levelUp, IEnumerable<MedalUnlock> medals)
    {
        if (levelUp is not null) _queue.Enqueue(new LevelUpCelebration(levelUp));
        foreach (var m in medals) _queue.Enqueue(new MedalCelebration(m));
        if (_queue.Count > 0) Changed?.Invoke();
    }

    public void Dismiss()
    {
        if (_queue.Count > 0) _queue.Dequeue();
        Changed?.Invoke();
    }
}

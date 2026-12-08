using DeHetWoorden.Core.Player;
using DeHetWoorden.Core.Progress;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Core.Training;

/// <summary>Chooses which words a session asks, in which order.</summary>
public static class SessionPlanner
{
    public const int DefaultSessionSize = 20;

    /// <summary>How long a blitz round lasts.</summary>
    public const int BlitzSeconds = 60;
    private const int BlitzQueueSize = 200;

    /// <param name="filter">Topic name (Topic mode) or rule tag (Rule mode); ignored otherwise.</param>
    public static IReadOnlyList<TrainingItem> Plan(
        IReadOnlyList<Word> words,
        PlayerState player,
        TrainingMode mode,
        DateTime now,
        Random random,
        string? filter = null,
        int size = DefaultSessionSize)
    {
        var pool = Pool(words, player, mode, filter).ToList();
        if (pool.Count == 0)
        {
            return [];
        }

        if (mode == TrainingMode.Blitz)
        {
            var queue = new List<TrainingItem>(BlitzQueueSize);
            while (queue.Count < BlitzQueueSize)
            {
                queue.AddRange(Shuffle(pool, random).Select(w => new TrainingItem(w)));
            }

            return queue.Take(BlitzQueueSize).ToList();
        }

        var ordered = OrderByPriority(pool, player, now, random).Take(size);
        return mode == TrainingMode.Sentences
            ? ordered.Select(w => SentencePrompts.Create(w, random)).ToList()
            : ordered.Select(w => new TrainingItem(w)).ToList();
    }

    /// <summary>Words eligible for a mode (before ordering).</summary>
    public static IEnumerable<Word> Pool(IReadOnlyList<Word> words, PlayerState player, TrainingMode mode, string? filter) => mode switch
    {
        TrainingMode.Topic => words.Where(w => string.Equals(w.Topic, filter, StringComparison.OrdinalIgnoreCase)),
        TrainingMode.Rule => words.Where(w => string.Equals(w.RuleTag, filter, StringComparison.OrdinalIgnoreCase)),
        TrainingMode.Mistakes => words.Where(w =>
            player.Words.TryGetValue(w.Text, out var p) && p.WasEverMissed && !p.IsLearned),
        _ => words
    };

    /// <summary>Due words first (lowest box first), then new words, then words not yet due (soonest first).</summary>
    private static IEnumerable<Word> OrderByPriority(List<Word> pool, PlayerState player, DateTime now, Random random)
    {
        var due = new List<(Word Word, WordProgress Progress)>();
        var fresh = new List<Word>();
        var later = new List<(Word Word, WordProgress Progress)>();

        foreach (var word in Shuffle(pool, random))
        {
            if (!player.Words.TryGetValue(word.Text, out var progress) || progress.LastAnsweredAt is null)
            {
                fresh.Add(word);
            }
            else if (progress.IsDue(now))
            {
                due.Add((word, progress));
            }
            else
            {
                later.Add((word, progress));
            }
        }

        return due.OrderBy(x => x.Progress.Box).Select(x => x.Word)
            .Concat(fresh)
            .Concat(later.OrderBy(x => x.Progress.NextReviewAt).Select(x => x.Word));
    }

    private static List<T> Shuffle<T>(IEnumerable<T> items, Random random)
    {
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }
}

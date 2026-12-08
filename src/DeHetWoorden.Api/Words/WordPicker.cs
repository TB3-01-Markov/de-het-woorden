using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Words;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Words;

/// <summary>Picks the words for a competition: a random selection, optionally from one topic.</summary>
public sealed class WordPicker(AppDbContext db)
{
    public async Task<IReadOnlyList<Word>> PickAsync(string? topic, int count)
    {
        var query = db.Words.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(topic))
        {
            var t = topic.Trim().ToLowerInvariant();
            query = query.Where(w => w.Topic == t);
        }

        // A topic has at most a few hundred words: shuffling them in memory is simpler than random SQL.
        var all = (await query.ToListAsync()).ToArray();
        Random.Shared.Shuffle(all);
        return all.Take(count).Select(w => w.ToWord()).ToList();
    }
}

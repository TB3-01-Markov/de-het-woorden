using DeHetWoorden.Core.Words;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Data;

public static class DbSeeder
{
    /// <summary>Creates the database if needed and fills the word list from the embedded CSV.</summary>
    public static async Task InitializeAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Words.AnyAsync())
        {
            return;
        }

        db.Words.AddRange(DefaultWords.All.Select(w => new WordEntity
        {
            Text = w.Text,
            Article = w.Article,
            Translation = w.Translation,
            Example = w.Example,
            Topic = w.Topic,
            RuleTag = w.RuleTag
        }));
        await db.SaveChangesAsync();
    }
}

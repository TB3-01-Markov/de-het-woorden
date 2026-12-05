using DeHetWoorden.Core.Words;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Data;

public static class DbSeeder
{
    private static readonly string[] TranslationColumns = ["TranslationFr", "TranslationRu", "TranslationUk"];

    /// <summary>Creates the database if needed and fills the word list from the embedded CSV.</summary>
    public static async Task InitializeAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await AddMissingColumnsAsync(db);

        if (!await db.Words.AnyAsync())
        {
            db.Words.AddRange(DefaultWords.All.Select(w => new WordEntity
            {
                Text = w.Text,
                Article = w.Article,
                Translation = w.Translation,
                Example = w.Example,
                Topic = w.Topic,
                RuleTag = w.RuleTag,
                TranslationFr = w.TranslationFr,
                TranslationRu = w.TranslationRu,
                TranslationUk = w.TranslationUk
            }));
            await db.SaveChangesAsync();
            return;
        }

        await FillMissingTranslationsAsync(db);
    }

    /// <summary>
    /// The project uses EnsureCreated (no migrations), which never changes an existing database.
    /// Databases created before the translation columns existed get them added here.
    /// </summary>
    private static async Task AddMissingColumnsAsync(AppDbContext db)
    {
        foreach (var column in TranslationColumns)
        {
            var exists = await db.Database
                .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM pragma_table_info('Words') WHERE name = {column}")
                .SingleAsync();
            if (exists == 0)
            {
                // Column names come from the constant list above, not from user input.
#pragma warning disable EF1002
                await db.Database.ExecuteSqlRawAsync($"ALTER TABLE Words ADD COLUMN {column} TEXT NULL");
#pragma warning restore EF1002
            }
        }
    }

    /// <summary>Words from the starter list that have no translations yet get them from the CSV.</summary>
    private static async Task FillMissingTranslationsAsync(AppDbContext db)
    {
        var defaults = DefaultWords.All.ToDictionary(w => w.Text, StringComparer.OrdinalIgnoreCase);
        var words = await db.Words
            .Where(w => w.TranslationFr == null && w.TranslationRu == null && w.TranslationUk == null)
            .ToListAsync();

        foreach (var word in words)
        {
            if (defaults.TryGetValue(word.Text, out var d))
            {
                word.TranslationFr = d.TranslationFr;
                word.TranslationRu = d.TranslationRu;
                word.TranslationUk = d.TranslationUk;
            }
        }

        await db.SaveChangesAsync();
    }
}

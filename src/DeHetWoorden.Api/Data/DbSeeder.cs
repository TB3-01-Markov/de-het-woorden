using DeHetWoorden.Core.Words;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Data;

public static class DbSeeder
{
    /// <summary>Applies EF Core migrations and fills the word list from the embedded CSV on first run.</summary>
    public static async Task InitializeAsync(AppDbContext db)
    {
        await ThrowIfCreatedWithoutMigrationsAsync(db);
        await db.Database.MigrateAsync();

        // Write-ahead logging: readers and the one writer no longer block each other, so a class answering
        // at the same time gets no "database is locked" errors. The mode is stored in the database file.
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");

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
            RuleTag = w.RuleTag,
            TranslationFr = w.TranslationFr,
            TranslationRu = w.TranslationRu,
            TranslationUk = w.TranslationUk,
            TranslationDe = w.TranslationDe,
            TranslationEs = w.TranslationEs,
            TranslationAr = w.TranslationAr,
            TranslationZh = w.TranslationZh
        }));
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Earlier versions created the database with EnsureCreated (no migration history).
    /// Migrations cannot upgrade such a database, so stop with a clear message instead of a cryptic SQL error.
    /// </summary>
    private static async Task ThrowIfCreatedWithoutMigrationsAsync(AppDbContext db)
    {
        if (await TableExistsAsync(db, "Words") && !await TableExistsAsync(db, "__EFMigrationsHistory"))
        {
            var file = db.Database.GetDbConnection().DataSource;
            throw new InvalidOperationException(
                $"The database '{file}' was created by an older version of the app without migrations. " +
                "Delete this file and start the app again: a new database with the word list is created automatically.");
        }
    }

    private static async Task<bool> TableExistsAsync(AppDbContext db, string table) =>
        await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = {table}")
            .SingleAsync() > 0;
}

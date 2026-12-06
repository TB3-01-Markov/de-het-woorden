using DeHetWoorden.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Api;

public class MigrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public void Migrations_MatchTheModel()
    {
        // Fails when the model was changed without `dotnet ef migrations add …`.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Empty(db.Database.GetPendingMigrations());
    }

    [Fact]
    public async Task ExistingStarterWords_GetTheTranslationsOfLaterAddedLanguages()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dhw-de-{Guid.NewGuid():N}.db");
        try
        {
            await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options);
            var migrator = db.GetService<IMigrator>();

            // A database from before German, Spanish, Arabic and Chinese: two starter words and the admin's own word.
            await migrator.MigrateAsync("UniqueNicknamePerRoom");
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO "Words" ("Text", "Article", "Translation") VALUES ('huis', 1, 'house'), ('Fiets', 0, 'bicycle'), ('kast', 0, 'cupboard');
                """);

            await migrator.MigrateAsync();

            var words = await db.Words.ToDictionaryAsync(w => w.Text);
            Assert.Equal(("Haus", "casa", "منزل", "房子"),
                (words["huis"].TranslationDe, words["huis"].TranslationEs, words["huis"].TranslationAr, words["huis"].TranslationZh));
            Assert.Equal("Fahrrad", words["Fiets"].TranslationDe); // the text column ignores case
            Assert.Null(words["kast"].TranslationDe);                // not a starter word: left for the admin
            Assert.Null(words["kast"].TranslationZh);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task DatabaseFromBeforeMigrations_StopsWithAClearMessage()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dhw-legacy-{Guid.NewGuid():N}.db");
        try
        {
            // How earlier versions created the database: EnsureCreated, no migration history.
            await using (var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options))
            {
                await db.Database.EnsureCreatedAsync();
            }

            await using var legacy = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.UseSetting("ConnectionStrings:Default", $"Data Source={path}");
            });

            var error = Assert.Throws<InvalidOperationException>(() => legacy.CreateClient());
            Assert.Contains("older version", error.Message);
            Assert.Contains(path, error.Message);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }
}

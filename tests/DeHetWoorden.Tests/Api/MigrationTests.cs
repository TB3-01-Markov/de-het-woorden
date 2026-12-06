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
    public async Task ExistingStarterWords_GetTheirGermanTranslation()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dhw-de-{Guid.NewGuid():N}.db");
        try
        {
            await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options);
            var migrator = db.GetService<IMigrator>();

            // A database from before German: starter words, one of them with the admin's own word added later.
            await migrator.MigrateAsync("UniqueNicknamePerRoom");
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO "Words" ("Text", "Article", "Translation") VALUES ('huis', 1, 'house'), ('Fiets', 0, 'bicycle'), ('kast', 0, 'cupboard');
                """);

            await migrator.MigrateAsync();

            var german = await db.Words.ToDictionaryAsync(w => w.Text, w => w.TranslationDe);
            Assert.Equal("Haus", german["huis"]);
            Assert.Equal("Fahrrad", german["Fiets"]); // the text column ignores case
            Assert.Null(german["kast"]);              // not a starter word: left for the admin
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

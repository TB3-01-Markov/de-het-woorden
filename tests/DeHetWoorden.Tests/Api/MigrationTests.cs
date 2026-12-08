using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Words;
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
    public async Task Database_UsesWriteAheadLogging()
    {
        // WAL lets readers and the writer work at the same time. Without it, a class of 200 players
        // in one challenge gets "database is locked" errors (see ChallengeLoadTests).
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var mode = await db.Database.SqlQueryRaw<string>("SELECT journal_mode AS \"Value\" FROM pragma_journal_mode").SingleAsync();

        Assert.Equal("wal", mode);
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
    public async Task AnswerForeignKey_KeepsAnswers_RemovesOrphans_AndCascades()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dhw-fk-{Guid.NewGuid():N}.db");
        try
        {
            await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options);
            var migrator = db.GetService<IMigrator>();

            // A database from before the foreign key: a room, one participant with two answers,
            // and an answer whose participant was removed when the room code was reused.
            await migrator.MigrateAsync("AddSpanishArabicChineseTranslations");
            var player = Guid.NewGuid();
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO "Challenges" ("Id", "Code", "HostTokenHash", "CreatedAt", "ExpiresAt") VALUES (1, 'DE-1234', 'h', '2026-12-01 10:00:00', '2026-12-01 11:00:00');
                INSERT INTO "Participants" ("Id", "PublicId", "RoomId", "PlayerId", "Nickname", "StatusLevel", "Score", "Correct", "Streak",
                    "TotalResponseMs", "NextIndex", "JoinedAt", "IsKicked")
                VALUES ({0}, {1}, 1, {2}, 'Anna', 1, 25, 2, 2, 3000, 2, '2026-12-01 10:01:00', 0);
                INSERT INTO "Answers" ("Id", "ParticipantId", "Index", "Chosen", "IsCorrect", "ResponseMs", "Points", "AnsweredAt")
                VALUES (7, {0}, 0, 'De', 1, 1500, 10, '2026-12-01 10:01:10'),
                       (8, {0}, 1, 'Het', 1, 1500, 15, '2026-12-01 10:01:20'),
                       (9, {3}, 0, 'De', 0, 900, 0, '2026-11-01 09:00:00');
                """,
                player, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

            await migrator.MigrateAsync();

            var answers = await db.Answers.OrderBy(a => a.Id).ToListAsync();
            Assert.Equal([7L, 8L], answers.Select(a => a.Id));                 // the orphan is gone
            Assert.All(answers, a => Assert.Equal(player, a.ParticipantId)); // the rest is unchanged
            Assert.Equal([10, 15], answers.Select(a => a.Points));

            // The rebuilt table still numbers new answers after the old ones.
            db.Answers.Add(new Answer { ParticipantId = player, Index = 2, Chosen = Article.De, AnsweredAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
            Assert.True(await db.Answers.MaxAsync(a => a.Id) > 8);

            // Removing a room now removes its participants and their answers too.
            await db.Challenges.Where(r => r.Id == 1).ExecuteDeleteAsync();
            Assert.Equal(0, await db.Participants.CountAsync());
            Assert.Equal(0, await db.Answers.CountAsync());
            Assert.Empty(await db.Database.SqlQueryRaw<string>("SELECT \"table\" AS \"Value\" FROM pragma_foreign_key_check").ToListAsync());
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

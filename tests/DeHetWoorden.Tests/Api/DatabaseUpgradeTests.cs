using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using DeHetWoorden.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Tests.Api;

public class DatabaseUpgradeTests
{
    [Fact]
    public async Task OldDatabaseWithoutTranslationColumns_IsUpgradedAndFilled()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dhw-old-{Guid.NewGuid():N}.db");
        try
        {
            // A database as created by the previous version: the full schema, but Words without translation columns.
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options;
            await using (var db = new AppDbContext(options))
            {
                await db.Database.EnsureCreatedAsync();
                await db.Database.ExecuteSqlRawAsync("""
                    ALTER TABLE Words DROP COLUMN TranslationFr;
                    ALTER TABLE Words DROP COLUMN TranslationRu;
                    ALTER TABLE Words DROP COLUMN TranslationUk;
                    INSERT INTO Words (Text, Article, Translation) VALUES ('huis', 'Het', 'house'), ('tafelkleed', 'Het', 'tablecloth');
                    """);
            }

            await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.UseSetting("ConnectionStrings:Default", $"Data Source={path}");
            });
            var words = await factory.CreateClient().GetFromJsonAsync<List<WordDto>>("/api/words");

            var huis = Assert.Single(words!, w => w.Text == "huis");
            Assert.Equal("дім", huis.TranslationUk);
            Assert.Equal("maison", huis.TranslationFr);
            Assert.Null(Assert.Single(words!, w => w.Text == "tafelkleed").TranslationRu); // not in the starter list
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }
}

using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace DeHetWoorden.Tests.Api;

public class DatabaseUpgradeTests
{
    [Fact]
    public async Task OldDatabaseWithoutTranslationColumns_IsUpgradedAndFilled()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dhw-old-{Guid.NewGuid():N}.db");
        try
        {
            // A database as created by the previous version: Words table without translation columns.
            using (var connection = new SqliteConnection($"Data Source={path}"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = """
                    CREATE TABLE Words (Id INTEGER PRIMARY KEY AUTOINCREMENT, Text TEXT NOT NULL COLLATE NOCASE, Article TEXT NOT NULL,
                        Translation TEXT NOT NULL, Example TEXT NULL, Topic TEXT NULL, RuleTag TEXT NULL);
                    INSERT INTO Words (Text, Article, Translation) VALUES ('huis', 'Het', 'house'), ('tafelkleed', 'Het', 'tablecloth');
                    """;
                command.ExecuteNonQuery();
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

using DeHetWoorden.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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

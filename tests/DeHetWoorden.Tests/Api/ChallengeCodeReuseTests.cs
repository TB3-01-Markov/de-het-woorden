using System.Net;
using System.Net.Http.Json;
using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Api;

/// <summary>
/// An ended challenge keeps its code for 30 days, so its link still shows the results — even while new
/// challenges are created. Codes are random, so the test leaves almost no free code: 19,800 of the 20,000
/// codes belong to challenges that ended 29 days ago, 200 are free.
/// </summary>
public class ChallengeCodeReuseTests(TimedApiFactory factory) : IClassFixture<TimedApiFactory>
{
    private const int FreeCodes = 200;

    private static readonly HashSet<string> Free =
        Enumerable.Range(10_000 - FreeCodes, FreeCodes).Select(i => $"HET-{i:D4}").ToHashSet();

    [Fact]
    public async Task NewChallenge_NeverTakesTheCodeOfAChallengeThatEndedLessThan30DaysAgo()
    {
        var http = factory.CreateClient();
        var now = factory.Clock.GetUtcNow().UtcDateTime;
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            """
            WITH RECURSIVE n(i) AS (SELECT 0 UNION ALL SELECT i + 1 FROM n WHERE i < 9999)
            INSERT INTO "Challenges" ("Code", "HostTokenHash", "CreatedAt", "ExpiresAt")
            SELECT printf('DE-%04d', i), 'hash', {0}, {1} FROM n
            UNION ALL
            SELECT printf('HET-%04d', i), 'hash', {0}, {1} FROM n WHERE i < {2};
            """,
            now.AddDays(-30), now.AddDays(-29), 10_000 - FreeCodes);

        for (var i = 0; i < 5; i++)
        {
            var created = await http.PostAsJsonAsync("/api/challenges", new CreateChallengeRequest(null, 10, 1));
            Assert.Equal(HttpStatusCode.OK, created.StatusCode);
            var code = (await created.Content.ReadFromJsonAsync<CreateChallengeResponse>())!.Code;
            Assert.Contains(code, Free); // HET-9800 … HET-9999
        }

        Assert.Equal(20_000 - FreeCodes, await db.Challenges.CountAsync(r => r.ExpiresAt < now)); // none was removed
        var old = await http.GetFromJsonAsync<ChallengeInfo>("/api/challenges/DE-0000");
        Assert.True(old!.IsExpired); // its link still shows the results
    }
}

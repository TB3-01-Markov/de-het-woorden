using System.Net;
using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace DeHetWoorden.Tests.Api;

public class RateLimitTests
{
    [Fact]
    public async Task CreatingTooManyRooms_Returns429_AndTooManyLiveGames_Returns503()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dhw-limits-{Guid.NewGuid():N}.db");
        try
        {
            await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.UseSetting("ConnectionStrings:Default", $"Data Source={path}");
                b.UseSetting("RateLimits:Enabled", "true");
                b.UseSetting("RateLimits:CreateRoomPer10Minutes", "3");
                b.UseSetting("RateLimits:MaxLiveGames", "1");
            });
            var http = factory.CreateClient();

            var firstLive = await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 5));
            var secondLive = await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 5));
            var challenge = await http.PostAsJsonAsync("/api/challenges", new CreateChallengeRequest(null, 10, 1));
            var tooMany = await http.PostAsJsonAsync("/api/challenges", new CreateChallengeRequest(null, 10, 1));

            Assert.Equal(HttpStatusCode.OK, firstLive.StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, secondLive.StatusCode); // only one live game at a time
            Assert.Equal(HttpStatusCode.OK, challenge.StatusCode);
            Assert.Equal(HttpStatusCode.TooManyRequests, tooMany.StatusCode);  // 4th room creation in the window
            Assert.Equal(ErrorCodes.RateLimited, (await tooMany.Content.ReadFromJsonAsync<ApiError>())?.Code);
            Assert.Equal(ErrorCodes.TooManyGames, (await secondLive.Content.ReadFromJsonAsync<ApiError>())?.Code);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }
}

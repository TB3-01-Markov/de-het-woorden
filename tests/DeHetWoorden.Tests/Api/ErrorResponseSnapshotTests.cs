using System.Net.Http.Headers;
using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.Hosting;

namespace DeHetWoorden.Tests.Api;

/// <summary>
/// Error responses of the live-game and word endpoints, exactly as clients receive them: status, content type and
/// body. Taken before these endpoints moved to <c>HttpOutcomes</c>; the move must not change a single byte.
/// </summary>
public class ErrorResponseSnapshotTests(ErrorResponseSnapshotTests.OneGameFactory factory) : IClassFixture<ErrorResponseSnapshotTests.OneGameFactory>
{
    private const string Json = "application/json; charset=utf-8";
    private static readonly WordDto Invalid = new(0, "", Article.De, "x", null, null, null);

    [Fact]
    public async Task LiveEndpoints()
    {
        var http = factory.CreateClient();

        await Expect(http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 15, 10)),
            400, Json, """{"code":"invalid_settings","error":"Word count must be 10, 20 or 30.","suggestion":null}""");
        await Expect(http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 3)),
            400, Json, """{"code":"invalid_settings","error":"Time per word must be 5–30 seconds.","suggestion":null}""");
        await Expect(http.PostAsJsonAsync("/api/live", new CreateLiveRequest("no such topic", 10, 10)),
            400, Json, """{"code":"no_words","error":"No words for this topic.","suggestion":null}""");
        (await http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 10))).EnsureSuccessStatusCode(); // the one game allowed
        await Expect(http.PostAsJsonAsync("/api/live", new CreateLiveRequest(null, 10, 10)),
            503, Json, """{"code":"too_many_games","error":"Too many live games right now. Please try again later.","suggestion":null}""");
        await Expect(http.GetAsync(new Uri("/api/live/NOPE-000", UriKind.Relative)),
            404, Json, """{"code":"game_not_found","error":"Game not found.","suggestion":null}""");
    }

    [Fact]
    public async Task WordEndpoints()
    {
        var admin = await AdminAsync();
        var huis = new WordDto(0, "huis", Article.Het, "house", null, null, null);
        var otherId = (await admin.GetFromJsonAsync<List<WordDto>>("/api/words"))!.First(w => w.Text != "huis").Id;

        await Expect(admin.PostAsJsonAsync("/api/admin/words", Invalid),
            400, Json, """{"code":"word_invalid","error":"Word is required (max 60 characters).","suggestion":null}""");
        await Expect(admin.PostAsJsonAsync("/api/admin/words", huis),
            409, Json, """{"code":"word_exists","error":"\"huis\" already exists.","suggestion":null}""");
        await Expect(admin.PutAsJsonAsync($"/api/admin/words/{otherId}", Invalid),
            400, Json, """{"code":"word_invalid","error":"Word is required (max 60 characters).","suggestion":null}""");
        await Expect(admin.PutAsJsonAsync($"/api/admin/words/{otherId}", huis with { Id = otherId }),
            409, Json, """{"code":"word_exists","error":"\"huis\" already exists.","suggestion":null}""");
        await Expect(admin.PutAsJsonAsync("/api/admin/words/99999", huis with { Id = 99999, Text = "zzz" }), 404, null, "");
        await Expect(admin.DeleteAsync(new Uri("/api/admin/words/99999", UriKind.Relative)), 404, null, "");
    }

    [Fact]
    public async Task WordImport_ReportsEachBadLine()
    {
        var admin = await AdminAsync();
        const string csv = "text;article;translation\nkastje;het;little cupboard\nfiets;des;bike\n\n# a comment\nboom;de\nhuis;het;house\nkastje;het;again";

        await Expect(admin.PostAsJsonAsync("/api/admin/words/import", new ImportWordsRequest(csv)), 200, Json,
            """{"added":1,"skippedDuplicates":["huis","kastje"],"errors":["Line 3: unknown article 'des'.","Line 6: expected at least 3 columns, got 2."]}""");
    }

    private static async Task Expect(Task<HttpResponseMessage> call, int status, string? contentType, string body)
    {
        var response = await call;
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.ToString());
        Assert.Equal(body, await response.Content.ReadAsStringAsync());
    }

    private async Task<HttpClient> AdminAsync()
    {
        var http = factory.CreateClient();
        var login = await http.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });
        var token = await login.Content.ReadFromJsonAsync<TokenResponse>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return http;
    }

    private sealed record TokenResponse(string AccessToken);

    /// <summary>Allows one live game, so the second one gets "too many games".</summary>
    public sealed class OneGameFactory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("RateLimits:MaxLiveGames", "1");
        }
    }
}

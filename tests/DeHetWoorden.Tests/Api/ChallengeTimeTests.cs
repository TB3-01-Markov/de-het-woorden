using System.Net;
using System.Net.Http.Json;
using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace DeHetWoorden.Tests.Api;

/// <summary>The API with a clock the test moves by hand.</summary>
public sealed class TimedApiFactory : ApiFactory
{
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}

/// <summary>Each test starts its own challenge at the current fake time, so the order of the tests does not matter.</summary>
public class ChallengeTimeTests(TimedApiFactory factory) : IClassFixture<TimedApiFactory>
{
    private readonly HttpClient _http = factory.CreateClient();
    private FakeTimeProvider Clock => factory.Clock;

    [Fact]
    public async Task Challenge_ClosesExactlyWhenTheTimeIsUp()
    {
        var created = await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 1));
        Assert.Equal(Clock.GetUtcNow().UtcDateTime.AddHours(1), created.ExpiresAt);
        var anna = await JoinAsync(created.Code, "Anna");

        Clock.Advance(TimeSpan.FromMinutes(59));
        Assert.False((await InfoAsync(created.Code)).IsExpired);
        await JoinAsync(created.Code, "Bram");
        await PostAsync<NextWordResponse>($"/api/challenges/{created.Code}/next", new NextWordRequest(anna.ParticipantId));

        Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True((await InfoAsync(created.Code)).IsExpired);

        var lateJoin = await _http.PostAsJsonAsync($"/api/challenges/{created.Code}/join", new JoinRequest(Guid.NewGuid(), "Cora", 1));
        await AssertEndedAsync(lateJoin);
        var lateWord = await _http.PostAsJsonAsync($"/api/challenges/{created.Code}/next", new NextWordRequest(anna.ParticipantId));
        await AssertEndedAsync(lateWord);

        // The results stay visible after the end.
        var board = await _http.GetFromJsonAsync<List<LeaderboardEntry>>($"/api/challenges/{created.Code}/leaderboard");
        Assert.Equal(2, board!.Count);
    }

    [Fact]
    public async Task ResponseTime_IsMeasuredByTheServer_AndAskingAgainDoesNotResetIt()
    {
        var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 24))).Code;
        var articles = (await _http.GetFromJsonAsync<List<WordDto>>("/api/words"))!.ToDictionary(w => w.Text, w => w.Article);
        var player = await JoinAsync(code, "Anna");

        // Answered at once: base points + full speed bonus.
        var first = await PostAsync<NextWordResponse>($"/api/challenges/{code}/next", new NextWordRequest(player.ParticipantId));
        var fast = await AnswerAsync(code, player.ParticipantId, first.Index, articles[first.Text!]);
        Assert.Equal(15, fast.Points);

        // 1 s, ask for the same word again (e.g. page reload), 2 s more: 3 s in total, no speed bonus.
        var second = await PostAsync<NextWordResponse>($"/api/challenges/{code}/next", new NextWordRequest(player.ParticipantId));
        Clock.Advance(TimeSpan.FromSeconds(1));
        var again = await PostAsync<NextWordResponse>($"/api/challenges/{code}/next", new NextWordRequest(player.ParticipantId));
        Assert.Equal(second.Text, again.Text);
        Clock.Advance(TimeSpan.FromSeconds(2));
        var slow = await AnswerAsync(code, player.ParticipantId, second.Index, articles[second.Text!]);
        Assert.Equal(10, slow.Points);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var answers = await db.Answers.Where(a => a.ParticipantId == player.ParticipantId).OrderBy(a => a.Index).ToListAsync();
        Assert.Equal([0, 3000], answers.Select(a => a.ResponseMs));
    }

    private async Task<(Guid ParticipantId, Guid PlayerId)> JoinAsync(string code, string nickname)
    {
        var playerId = Guid.NewGuid();
        var joined = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(playerId, nickname, 1));
        return (joined.ParticipantId, playerId);
    }

    private Task<ChallengeInfo> InfoAsync(string code) => _http.GetFromJsonAsync<ChallengeInfo>($"/api/challenges/{code}")!;

    private Task<ChallengeAnswerResponse> AnswerAsync(string code, Guid participantId, int index, Article article) =>
        PostAsync<ChallengeAnswerResponse>($"/api/challenges/{code}/answer", new ChallengeAnswerRequest(participantId, index, article));

    private static async Task AssertEndedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.Equal(ErrorCodes.ChallengeEnded, (await response.Content.ReadFromJsonAsync<ApiError>())!.Code);
    }

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _http.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}

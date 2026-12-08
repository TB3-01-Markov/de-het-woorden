using System.Net;
using System.Net.Http.Json;
using DeHetWoorden.Api.Challenges;
using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Api;

/// <summary>Ended challenges stay 30 days (the link still shows the results), then they are removed with everything in them.</summary>
public class ChallengeCleanupTests(TimedApiFactory factory) : IClassFixture<TimedApiFactory>
{
    private readonly HttpClient _http = factory.CreateClient();

    [Fact]
    public async Task EndedChallenge_StaysThirtyDays_ThenGoesWithItsPlayersAndAnswers()
    {
        var (code, participant) = await PlayedChallengeAsync(hours: 1);
        var newer = await CreateAsync(hours: 168);
        var end = factory.Clock.GetUtcNow().UtcDateTime.AddHours(1);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(0, await ChallengeCleanup.RemoveOldAsync(db, end.AddDays(30).AddMinutes(-1)));
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync(new Uri($"/api/challenges/{code}", UriKind.Relative))).StatusCode);

        Assert.Equal(1, await ChallengeCleanup.RemoveOldAsync(db, end.AddDays(30).AddMinutes(1)));

        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync(new Uri($"/api/challenges/{code}", UriKind.Relative))).StatusCode);
        Assert.False(await db.Participants.AnyAsync(p => p.Id == participant));
        Assert.False(await db.Answers.AnyAsync(a => a.ParticipantId == participant));
        Assert.True(await db.Challenges.AnyAsync(r => r.Code == newer)); // still running: untouched
    }

    [Fact]
    public async Task TheAppCleansUpByItself_OnceADay()
    {
        var code = await CreateAsync(hours: 1);

        // The clean-up wakes up once a day; move the clock a day at a time, as real days pass.
        for (var day = 0; day < 40 && await ExistsAsync(code); day++)
        {
            factory.Clock.Advance(TimeSpan.FromDays(1));
            await Task.Delay(50);
        }

        for (var i = 0; i < 100 && await ExistsAsync(code); i++)
        {
            await Task.Delay(50); // the last clean-up may still be running
        }

        Assert.False(await ExistsAsync(code));
    }

    private async Task<bool> ExistsAsync(string code)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Challenges.AnyAsync(r => r.Code == code);
    }

    private async Task<string> CreateAsync(int hours)
    {
        var response = await _http.PostAsJsonAsync("/api/challenges", new CreateChallengeRequest(null, 10, hours));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateChallengeResponse>())!.Code;
    }

    /// <summary>A one-hour challenge where Anna answered the first word.</summary>
    private async Task<(string Code, Guid ParticipantId)> PlayedChallengeAsync(int hours)
    {
        var code = await CreateAsync(hours);
        var join = await _http.PostAsJsonAsync($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "Anna", 1));
        var participant = (await join.Content.ReadFromJsonAsync<ChallengeJoinResponse>())!.ParticipantId;
        var next = await _http.PostAsJsonAsync($"/api/challenges/{code}/next", new NextWordRequest(participant));
        var word = (await next.Content.ReadFromJsonAsync<NextWordResponse>())!;
        var answer = await _http.PostAsJsonAsync($"/api/challenges/{code}/answer", new ChallengeAnswerRequest(participant, word.Index, Article.De));
        answer.EnsureSuccessStatusCode();
        return (code, participant);
    }
}

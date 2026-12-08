using System.Net;
using System.Net.Http.Json;
using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Api;

public class ChallengeApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _http = factory.CreateClient();

    [Fact]
    public async Task Words_AreSeededFromTheEmbeddedList()
    {
        var words = await _http.GetFromJsonAsync<List<WordDto>>("/api/words");

        Assert.Equal(DefaultWords.All.Count, words!.Count);
        Assert.Contains(words, w => w.Text == "huis" && w.Article == Article.Het);
    }

    [Fact]
    public async Task FullChallenge_TwoPlayers_RankedByScore()
    {
        var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 24))).Code;
        var words = (await _http.GetFromJsonAsync<List<WordDto>>("/api/words"))!.ToDictionary(w => w.Text, w => w.Article);

        var anna = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "Anna", 1));
        var bram = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "Bram", 1));

        await PlayAsync(code, anna.ParticipantId, w => words[w]);                                   // all correct
        await PlayAsync(code, bram.ParticipantId, w => words[w] == Article.De ? Article.Het : Article.De); // all wrong

        var board = await _http.GetFromJsonAsync<List<LeaderboardEntry>>($"/api/challenges/{code}/leaderboard");
        Assert.Equal("Anna", board![0].Nickname);
        Assert.Equal(anna.PublicId, board[0].PublicId);
        Assert.True(board[0].Score >= 100);
        Assert.Equal(10, board[0].Correct);
        Assert.Equal(0, board[1].Score);
        Assert.All(board, e => Assert.True(e.Finished));
    }

    [Fact]
    public async Task TakenNickname_Returns409WithSuggestion_AndRejoinKeepsParticipant()
    {
        var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest("eten", 10, 1))).Code;
        var player = Guid.NewGuid();
        var first = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(player, "Kostia", 2));

        var conflict = await _http.PostAsJsonAsync($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "kostia", 1));
        var again = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(player, "Other", 2));

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var error = (await conflict.Content.ReadFromJsonAsync<ApiError>())!;
        Assert.Equal(ErrorCodes.NicknameTaken, error.Code);
        Assert.Equal("kostia 2", error.Suggestion);
        Assert.Equal(first.ParticipantId, again.ParticipantId);
        Assert.Equal("Kostia", again.Nickname);
    }

    [Fact]
    public async Task AnswerWithoutAskingForTheWord_IsRejected()
    {
        var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 1))).Code;
        var p = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "Anna", 1));

        var response = await _http.PostAsJsonAsync($"/api/challenges/{code}/answer", new ChallengeAnswerRequest(p.ParticipantId, 0, Article.De));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task OnlyTheHostToken_CanRemovePlayers()
    {
        var created = await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 1));
        var code = created.Code;
        var p = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "Troll", 1));

        var noToken = await RemoveAsync(code, p.PublicId, token: null);
        var wrongToken = await RemoveAsync(code, p.PublicId, token: "00112233445566778899AABBCCDDEEFF");
        var byHost = await RemoveAsync(code, p.PublicId, created.HostToken);
        var next = await _http.PostAsJsonAsync($"/api/challenges/{code}/next", new NextWordRequest(p.ParticipantId));

        Assert.Equal(HttpStatusCode.Forbidden, noToken.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, wrongToken.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, byHost.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, next.StatusCode);
    }

    [Fact]
    public async Task PublicResponses_ContainNoPrivateIds()
    {
        // Regression test for REVIEW.md item 1: knowing the room code must not reveal anyone's private player id
        // or secret participant id (with those you could play as someone else or remove players).
        var created = await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 1));
        var hostPlayer = Guid.NewGuid();
        var host = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{created.Code}/join", new JoinRequest(hostPlayer, "Teacher", 1));

        var info = await _http.GetStringAsync($"/api/challenges/{created.Code}");
        var board = await _http.GetStringAsync($"/api/challenges/{created.Code}/leaderboard");

        foreach (var json in new[] { info, board })
        {
            Assert.DoesNotContain(hostPlayer.ToString(), json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(host.ParticipantId.ToString(), json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(created.HostToken, json, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ParallelAnswersToTheSameWord_OnlyOneIsAccepted()
    {
        // REVIEW.md item 4: before the fix, 8 parallel requests were accepted 2–4 times.
        var words = (await _http.GetFromJsonAsync<List<WordDto>>("/api/words"))!.ToDictionary(w => w.Text, w => w.Article);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 1))).Code;
            var p = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "Anna", 1));
            var next = await PostAsync<NextWordResponse>($"/api/challenges/{code}/next", new NextWordRequest(p.ParticipantId));
            var answer = new ChallengeAnswerRequest(p.ParticipantId, next.Index, words[next.Text!]);

            var responses = await Task.WhenAll(Enumerable.Range(0, 8)
                .Select(_ => _http.PostAsJsonAsync($"/api/challenges/{code}/answer", answer)));

            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.OK), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await db.Answers.CountAsync(a => a.ParticipantId == p.ParticipantId));
        }
    }

    [Fact]
    public async Task ParallelJoinsWithTheSameNickname_OnlyOneGetsIt()
    {
        // REVIEW.md item 11: without a unique index all of them could join as "Anna".
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 1))).Code;

            var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
                _http.PostAsJsonAsync($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), i % 2 == 0 ? "Anna" : "anna", 1))));

            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
            foreach (var conflict in responses.Where(r => r.StatusCode != HttpStatusCode.OK))
            {
                Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
                var error = (await conflict.Content.ReadFromJsonAsync<ApiError>())!;
                Assert.Equal(ErrorCodes.NicknameTaken, error.Code);
                Assert.NotNull(error.Suggestion);
            }
        }
    }

    [Fact]
    public async Task DoubleTapOnJoin_GivesTheSameParticipant()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(null, 10, 1))).Code;
            var request = new JoinRequest(Guid.NewGuid(), "Anna", 1);

            var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _http.PostAsJsonAsync($"/api/challenges/{code}/join", request)));

            Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
            var ids = await Task.WhenAll(responses.Select(r => r.Content.ReadFromJsonAsync<ChallengeJoinResponse>()));
            Assert.Single(ids.Select(j => j!.ParticipantId).Distinct());
        }
    }

    [Fact]
    public async Task InvalidSettings_AreRejected()
    {
        var response = await _http.PostAsJsonAsync("/api/challenges", new CreateChallengeRequest(null, 7, 24));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task QrCode_IsAnSvgForJoinLinksOnly()
    {
        var ok = await _http.GetAsync("/api/qr?url=" + Uri.EscapeDataString("https://dehetwoorden.example/c/HET-1234"));
        var otherPath = await _http.GetAsync("/api/qr?url=" + Uri.EscapeDataString("https://evil.example/login"));
        var withQuery = await _http.GetAsync("/api/qr?url=" + Uri.EscapeDataString("https://x.example/c/HET-1234?x=1"));
        var badScheme = await _http.GetAsync("/api/qr?url=" + Uri.EscapeDataString("javascript:alert(1)//c/HET-1234"));

        Assert.Equal("image/svg+xml", ok.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<svg", await ok.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, otherPath.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, withQuery.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badScheme.StatusCode);
    }

    private Task<HttpResponseMessage> RemoveAsync(string code, Guid publicId, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/challenges/{code}/participants/{publicId}");
        if (token is not null) request.Headers.Add("X-Host-Token", token);
        return _http.SendAsync(request);
    }

    private async Task PlayAsync(string code, Guid participantId, Func<string, Article> choose)
    {
        while (true)
        {
            var next = await PostAsync<NextWordResponse>($"/api/challenges/{code}/next", new NextWordRequest(participantId));
            if (next.Finished) return;
            await PostAsync<ChallengeAnswerResponse>($"/api/challenges/{code}/answer",
                new ChallengeAnswerRequest(participantId, next.Index, choose(next.Text!)));
        }
    }

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _http.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}

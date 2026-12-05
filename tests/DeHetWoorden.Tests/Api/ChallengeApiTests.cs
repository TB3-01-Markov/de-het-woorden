using System.Net;
using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;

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
        var host = Guid.NewGuid();
        var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(host, null, 10, 24))).Code;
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
        var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(Guid.NewGuid(), "eten", 10, 1))).Code;
        var player = Guid.NewGuid();
        var first = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(player, "Kostia", 2));

        var conflict = await _http.PostAsJsonAsync($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "kostia", 1));
        var again = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(player, "Other", 2));

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal("kostia 2", (await conflict.Content.ReadFromJsonAsync<ApiError>())!.Suggestion);
        Assert.Equal(first.ParticipantId, again.ParticipantId);
        Assert.Equal("Kostia", again.Nickname);
    }

    [Fact]
    public async Task AnswerWithoutAskingForTheWord_IsRejected()
    {
        var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(Guid.NewGuid(), null, 10, 1))).Code;
        var p = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "Anna", 1));

        var response = await _http.PostAsJsonAsync($"/api/challenges/{code}/answer", new ChallengeAnswerRequest(p.ParticipantId, 0, Article.De));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task HostCanRemovePlayer_OthersCannot()
    {
        var host = Guid.NewGuid();
        var code = (await PostAsync<CreateChallengeResponse>("/api/challenges", new CreateChallengeRequest(host, null, 10, 1))).Code;
        var p = await PostAsync<ChallengeJoinResponse>($"/api/challenges/{code}/join", new JoinRequest(Guid.NewGuid(), "Troll", 1));

        var notHost = await _http.DeleteAsync($"/api/challenges/{code}/participants/{p.PublicId}?host={Guid.NewGuid()}");
        var byHost = await _http.DeleteAsync($"/api/challenges/{code}/participants/{p.PublicId}?host={host}");
        var next = await _http.PostAsJsonAsync($"/api/challenges/{code}/next", new NextWordRequest(p.ParticipantId));

        Assert.Equal(HttpStatusCode.Forbidden, notHost.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, byHost.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, next.StatusCode);
    }

    [Fact]
    public async Task InvalidSettings_AreRejected()
    {
        var response = await _http.PostAsJsonAsync("/api/challenges", new CreateChallengeRequest(Guid.NewGuid(), null, 7, 24));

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

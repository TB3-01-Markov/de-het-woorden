using System.Net;
using System.Net.Http.Json;
using Bunit;
using DeHetWoorden.Client.Pages;
using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Tests.Client;

/// <summary>Joining a challenge: a taken nickname shows the server's error in the interface language, with a suggestion.</summary>
public class ChallengePageTests() : ClientTestBase(language: "ru")
{
    private const string Code = "HET-1234";

    [Fact]
    public void TakenNickname_IsTranslatedByCode_AndTheSuggestionJoins()
    {
        Server.OnJson(HttpMethod.Get, $"api/challenges/{Code}",
            new ChallengeInfo(Code, null, 10, DateTime.UtcNow.AddHours(1), false, 1));
        Server.OnJson(HttpMethod.Get, $"api/challenges/{Code}/leaderboard", new List<LeaderboardEntry>());
        Server.On(HttpMethod.Post, $"api/challenges/{Code}/join", async request =>
        {
            var join = (await request.Content!.ReadFromJsonAsync<JoinRequest>())!;
            return join.Nickname == "anna"
                ? FakeServer.Json(new ApiError(ErrorCodes.NicknameTaken, "This nickname is taken.", "anna 2"), HttpStatusCode.Conflict)
                : FakeServer.Json(new ChallengeJoinResponse(Guid.NewGuid(), Guid.NewGuid(), join.Nickname, 0, 0));
        });
        Server.OnJson(HttpMethod.Post, $"api/challenges/{Code}/next", new NextWordResponse(false, 0, 10, "huis"));

        var page = Render<Challenge>(p => p.Add(c => c.Code, Code.ToLowerInvariant()));
        page.WaitForElement("#nick").Change("anna");
        page.Find("form").Submit();

        // Russian text, although the server only sent a code and English.
        page.WaitForAssertion(() => Assert.Equal("Этот ник уже занят.", page.Find("p.error").TextContent.Trim()));
        var suggestion = page.Find("form button[type=button]");
        Assert.Contains("anna 2", suggestion.TextContent);

        suggestion.Click();

        page.WaitForAssertion(() => Assert.Equal("huis", page.Find(".word").TextContent.Trim()));
        Assert.Equal(2, Server.Requests.Count(r => r.Path.EndsWith("/join", StringComparison.Ordinal)));
        Assert.Contains("anna 2", Server.Requests.Last(r => r.Path.EndsWith("/join", StringComparison.Ordinal)).Body);
    }
}

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Tests.Api;
using Xunit.Abstractions;

namespace DeHetWoorden.Tests.Load;

/// <summary>
/// A whole class plays one challenge at the same time: 200 players, 10 words each, 0.5–1.5 s of thinking
/// between words. Real API, real SQLite file, server in memory. Prints errors and response times.
/// </summary>
public class ChallengeLoadTests(ITestOutputHelper output)
{
    private const int Players = 200;
    private const int WordsPerPlayer = 10;

    [LoadTestFact]
    public async Task TwoHundredPlayers_AnswerAtTheSameTime_WithoutErrors()
    {
        await using var factory = new ApiFactory();
        var http = factory.CreateClient();
        var articles = (await http.GetFromJsonAsync<List<WordDto>>("/api/words"))!.ToDictionary(w => w.Text, w => w.Article);
        var created = await http.PostAsJsonAsync("/api/challenges", new CreateChallengeRequest(null, WordsPerPlayer, 1));
        var code = (await created.Content.ReadFromJsonAsync<CreateChallengeResponse>())!.Code;

        var players = await Task.WhenAll(Enumerable.Range(0, Players).Select(async i =>
        {
            var client = factory.CreateClient();
            var join = await client.PostAsJsonAsync($"/api/challenges/{code}/join",
                new JoinRequest(Guid.NewGuid(), $"Speler {i:000}", 1));
            return (Client: client, (await join.Content.ReadFromJsonAsync<ChallengeJoinResponse>())!.ParticipantId);
        }));

        var errors = new ConcurrentBag<string>();
        var times = new ConcurrentBag<long>();
        await Task.WhenAll(players.Select(async player =>
        {
            for (var word = 0; word < WordsPerPlayer; word++)
            {
                await Task.Delay(500 + Random.Shared.Next(1000)); // thinking, like a real player
                var clock = Stopwatch.StartNew();
                try
                {
                    var next = await player.Client.PostAsJsonAsync($"/api/challenges/{code}/next", new NextWordRequest(player.ParticipantId));
                    next.EnsureSuccessStatusCode();
                    var question = (await next.Content.ReadFromJsonAsync<NextWordResponse>())!;
                    var answer = await player.Client.PostAsJsonAsync($"/api/challenges/{code}/answer",
                        new ChallengeAnswerRequest(player.ParticipantId, question.Index, articles[question.Text!]));
                    answer.EnsureSuccessStatusCode();
                }
                catch (Exception ex)
                {
                    errors.Add(ex.GetBaseException().Message); // in the test server a 500 arrives as the server's exception
                }

                times.Add(clock.ElapsedMilliseconds);
            }
        }));

        var sorted = times.Order().ToArray();
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"RESULT cores={Environment.ProcessorCount} errors={errors.Count}/{sorted.Length} " +
            $"median={sorted[sorted.Length / 2]} ms p95={sorted[(int)(sorted.Length * 0.95)]} ms max={sorted[^1]} ms"));
        foreach (var message in errors.Distinct().Take(3))
        {
            output.WriteLine("ERROR " + message);
        }

        Assert.Empty(errors);
    }
}

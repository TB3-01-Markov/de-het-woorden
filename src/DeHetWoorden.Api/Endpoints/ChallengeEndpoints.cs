using DeHetWoorden.Api.Challenges;
using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Api.Endpoints;

/// <summary>HTTP routes for challenges. The rules live in <see cref="ChallengeService"/>.</summary>
public static class ChallengeEndpoints
{
    public static void MapChallengeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/challenges");

        group.MapPost("", async (CreateChallengeRequest request, ChallengeService challenges) =>
                (await challenges.CreateAsync(request)).ToHttp())
            .RequireRateLimiting(RateLimitSetup.CreateRoom);

        group.MapGet("/{code}", async (string code, ChallengeService challenges) =>
            (await challenges.InfoAsync(code)).ToHttp());

        group.MapPost("/{code}/join", async (string code, JoinRequest request, ChallengeService challenges) =>
                (await challenges.JoinAsync(code, request)).ToHttp())
            .RequireRateLimiting(RateLimitSetup.JoinRoom);

        group.MapPost("/{code}/next", async (string code, NextWordRequest request, ChallengeService challenges) =>
            (await challenges.NextAsync(code, request.ParticipantId)).ToHttp());

        group.MapPost("/{code}/answer", async (string code, ChallengeAnswerRequest request, ChallengeService challenges) =>
            (await challenges.AnswerAsync(code, request)).ToHttp());

        group.MapGet("/{code}/leaderboard", async (string code, ChallengeService challenges) =>
            (await challenges.LeaderboardAsync(code)).ToHttp());

        group.MapDelete("/{code}/participants/{publicId:guid}", async (string code, Guid publicId, HttpRequest request, ChallengeService challenges) =>
        {
            var removed = await challenges.RemoveAsync(code, publicId, request.Headers[Protocol.HostTokenHeader]);
            return removed.Error is not null ? removed.ToHttp()
                : removed.Value ? Results.NoContent()
                : Results.NotFound();
        });
    }
}

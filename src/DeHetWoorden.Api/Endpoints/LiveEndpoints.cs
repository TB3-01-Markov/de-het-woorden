using DeHetWoorden.Api.Data;
using DeHetWoorden.Api.Live;
using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Api.Endpoints;

public static class LiveEndpoints
{
    private static readonly int[] AllowedWordCounts = [10, 20, 30];

    public static void MapLiveEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/live", async (CreateLiveRequest request, AppDbContext db, LiveGameService games) =>
        {
            if (!AllowedWordCounts.Contains(request.WordCount))
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidSettings, "Word count must be 10, 20 or 30."));
            if (request.SecondsPerWord is < 5 or > 30)
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidSettings, "Time per word must be 5–30 seconds."));

            var words = await ChallengeEndpoints.PickWordsAsync(db, request.Topic, request.WordCount);
            if (words.Count == 0)
                return Results.BadRequest(ApiError.For(ErrorCodes.NoWords));

            var created = games.Create(words, request.SecondsPerWord);
            return created is null
                ? Results.Json(ApiError.For(ErrorCodes.TooManyGames), statusCode: StatusCodes.Status503ServiceUnavailable)
                : Results.Ok(created);
        }).RequireRateLimiting(RateLimitSetup.CreateRoom);

        app.MapGet("/api/live/{code}", (string code, LiveGameService games) =>
        {
            var game = games.Find(code);
            if (game is null) return Results.NotFound(ApiError.For(ErrorCodes.GameNotFound));
            lock (game) return Results.Ok(new { game.Code, Phase = game.Phase.ToString(), Players = game.Players.Count, WordCount = game.Words.Count });
        });
    }
}

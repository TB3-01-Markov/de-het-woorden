using DeHetWoorden.Api.Live;
using DeHetWoorden.Api.Words;
using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Api.Endpoints;

public static class LiveEndpoints
{

    public static void MapLiveEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/live", async (CreateLiveRequest request, WordPicker wordPicker, LiveGameService games) =>
        {
            if (!CompetitionSettings.WordCounts.Contains(request.WordCount))
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidSettings, CompetitionSettings.WordCountRule));
            if (!CompetitionSettings.IsValidSecondsPerWord(request.SecondsPerWord))
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidSettings, CompetitionSettings.SecondsPerWordRule));

            var words = await wordPicker.PickAsync(request.Topic, request.WordCount);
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

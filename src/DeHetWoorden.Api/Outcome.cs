using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Api;

/// <summary>
/// What an operation produced: a value, or an error for the client (with a code from <see cref="ErrorCodes"/>).
/// The service decides what happened; the endpoint decides how that looks in HTTP (<see cref="HttpOutcomes"/>).
/// </summary>
public readonly record struct Outcome<T>(T? Value, ApiError? Error)
{
    public static implicit operator Outcome<T>(T value) => new(value, null);

    public static implicit operator Outcome<T>(ApiError error) => new(default, error);
}

/// <summary>How outcomes and error codes look in HTTP — one table for the whole API.</summary>
public static class HttpOutcomes
{
    public static IResult ToHttp<T>(this Outcome<T> outcome) =>
        outcome.Error is { } error ? Error(error) : Results.Ok(outcome.Value);

    /// <summary>An error as JSON, with the status its code has in <see cref="StatusFor"/>.</summary>
    public static IResult Error(ApiError error) => Results.Json(error, statusCode: StatusFor(error.Code));

    public static int StatusFor(string code) => code switch
    {
        ErrorCodes.ChallengeNotFound or ErrorCodes.NotJoined or ErrorCodes.GameNotFound => StatusCodes.Status404NotFound,
        ErrorCodes.Removed or ErrorCodes.HostOnly => StatusCodes.Status403Forbidden,
        ErrorCodes.ChallengeEnded => StatusCodes.Status410Gone,
        ErrorCodes.NicknameTaken or ErrorCodes.TryAgain or ErrorCodes.AlreadyAnswered
            or ErrorCodes.NextWordFirst or ErrorCodes.WordExists => StatusCodes.Status409Conflict,
        ErrorCodes.TooManyGames => StatusCodes.Status503ServiceUnavailable,
        ErrorCodes.RateLimited => StatusCodes.Status429TooManyRequests,
        // Invalid settings, no words, nickname rules, a full room, an invalid word.
        _ => StatusCodes.Status400BadRequest
    };
}

using DeHetWoorden.Core.Competition;

namespace DeHetWoorden.Core.Contracts;

/// <summary>
/// Stable error codes shared by the API and the client. The client translates and decides by code;
/// the English text is a default for logs, tools and codes the client does not know.
/// </summary>
public static class ErrorCodes
{
    public const string Unknown = "unknown";
    public const string InvalidSettings = "invalid_settings";
    public const string NoWords = "no_words";
    public const string ChallengeNotFound = "challenge_not_found";
    public const string ChallengeEnded = "challenge_ended";
    public const string ChallengeFull = "challenge_full";
    public const string NotJoined = "not_joined";
    public const string Removed = "removed";
    public const string NicknameLength = "nickname_length";
    public const string NicknameBlocked = "nickname_blocked";
    public const string NicknameTaken = "nickname_taken";
    public const string NextWordFirst = "next_word_first";
    public const string TryAgain = "try_again";
    public const string AlreadyAnswered = "already_answered";
    public const string HostOnly = "host_only";
    public const string RateLimited = "rate_limited";
    public const string TooManyGames = "too_many_games";
    public const string GameNotFound = "game_not_found";
    public const string GameEnded = "game_ended";
    public const string GameFull = "game_full";
    public const string GameStarted = "game_started";
    public const string NoPlayers = "no_players";
    public const string WordInvalid = "word_invalid";
    public const string WordExists = "word_exists";

    // Used by the client only.
    public const string Offline = "offline";
    public const string LoginAgain = "login_again";

    private static readonly Dictionary<string, string> English = new()
    {
        [Unknown] = "Something went wrong.",
        [InvalidSettings] = "These settings are not allowed.",
        [NoWords] = "No words for this topic.",
        [ChallengeNotFound] = "Challenge not found.",
        [ChallengeEnded] = "This challenge has ended.",
        [ChallengeFull] = "This challenge is full.",
        [NotJoined] = "Join the challenge first.",
        [Removed] = "You were removed by the organizer.",
        [NicknameLength] = $"Use {Nicknames.MinLength}–{Nicknames.MaxLength} characters.",
        [NicknameBlocked] = "Please choose another nickname.",
        [NicknameTaken] = "This nickname is taken.",
        [NextWordFirst] = "Ask for the next word first.",
        [TryAgain] = "Please try again.",
        [AlreadyAnswered] = "This answer was already received.",
        [HostOnly] = "Only the organizer can do this.",
        [RateLimited] = "Too many requests. Please wait a moment and try again.",
        [TooManyGames] = "Too many live games right now. Please try again later.",
        [GameNotFound] = "Game not found.",
        [GameEnded] = "This game has ended.",
        [GameFull] = $"This game is full ({LiveGame.MaxPlayers} players).",
        [GameStarted] = "The game has already started.",
        [NoPlayers] = "Wait for at least one player.",
        [WordInvalid] = "This word is not valid.",
        [WordExists] = "This word already exists.",
        [Offline] = "No connection. Competitions need the internet.",
        [LoginAgain] = "Please log in again.",
    };

    public static IReadOnlyCollection<string> All => English.Keys;

    public static string Describe(string code) => English.GetValueOrDefault(code, English[Unknown]);
}

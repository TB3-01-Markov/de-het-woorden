using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Core.Contracts;

// Shared between the Blazor client and the API.

public sealed record WordDto(
    int Id, string Text, Article Article, string Translation, string? Example, string? Topic, string? RuleTag,
    string? TranslationFr = null, string? TranslationRu = null, string? TranslationUk = null, string? TranslationDe = null,
    string? TranslationEs = null, string? TranslationAr = null, string? TranslationZh = null)
{
    // Named arguments: the translations are all strings, so a swapped pair would still compile.
    public Word ToWord() => new(
        Text: Text, Article: Article, Translation: Translation, Example: Example, Topic: Topic, RuleTag: RuleTag,
        TranslationFr: TranslationFr, TranslationRu: TranslationRu, TranslationUk: TranslationUk, TranslationDe: TranslationDe,
        TranslationEs: TranslationEs, TranslationAr: TranslationAr, TranslationZh: TranslationZh);
}

public sealed record ImportWordsRequest(string Csv);
public sealed record ImportWordsResponse(int Added, IReadOnlyList<string> SkippedDuplicates, IReadOnlyList<string> Errors);

/// <param name="Code">Stable code from <see cref="ErrorCodes"/>; clients decide and translate by it.</param>
/// <param name="Error">English description (default text).</param>
/// <param name="Suggestion">For a taken nickname: a free variant to offer.</param>
public sealed record ApiError(string Code, string Error, string? Suggestion = null)
{
    public static ApiError For(string code, string? suggestion = null) => new(code, ErrorCodes.Describe(code), suggestion);
}

public sealed record JoinRequest(Guid PlayerId, string Nickname, int StatusLevel);

/// <param name="PublicId">A per-room id that is safe to show to others (never the private player id).</param>
public sealed record LeaderboardEntry(
    int Rank, Guid PublicId, string Nickname, int StatusLevel, int Score, int Correct, long TotalResponseMs, bool Finished);

// Challenge: everyone plays the same words whenever they like, until the room expires.

public sealed record CreateChallengeRequest(string? Topic, int WordCount, int DurationHours);

/// <param name="HostToken">Secret proof of being the organizer (send it in the X-Host-Token header). Keep it on this device.</param>
public sealed record CreateChallengeResponse(string Code, DateTime ExpiresAt, string HostToken);

/// <summary>Public room information. Contains no private ids: anyone with the code can read it.</summary>
public sealed record ChallengeInfo(string Code, string? Topic, int WordCount, DateTime ExpiresAt, bool IsExpired, int ParticipantCount);
/// <param name="ParticipantId">Secret: used to fetch words and answer. Keep it on this device.</param>
public sealed record ChallengeJoinResponse(Guid ParticipantId, Guid PublicId, string Nickname, int NextIndex, int Score);
public sealed record NextWordRequest(Guid ParticipantId);
public sealed record NextWordResponse(bool Finished, int Index, int Total, string? Text);
public sealed record ChallengeAnswerRequest(Guid ParticipantId, int Index, Article Article);
public sealed record ChallengeAnswerResponse(bool Correct, Article CorrectArticle, string WithArticle, int Points, int Score, int Streak, bool Finished);

// Live: Kahoot-style, everyone answers the same word at the same time (SignalR).

public sealed record CreateLiveRequest(string? Topic, int WordCount, int SecondsPerWord);
public sealed record CreateLiveResponse(string Code, string HostToken);

public sealed record LivePlayer(Guid PublicId, string Nickname, int StatusLevel, int Score, bool Connected);
public sealed record LiveQuestion(int Index, int Total, string Text, int SecondsPerWord, double SecondsLeft, int AnswerCount, int PlayerCount);
public sealed record LiveReveal(int Index, Article Article, string WithArticle, int CorrectCount, int AnswerCount, IReadOnlyList<LeaderboardEntry> Top);
public sealed record LivePersonalResult(int Index, bool Answered, bool Correct, int Points, int Score, int Rank, int Streak);
public sealed record LiveState(
    string Code,
    string Phase,
    int WordCount,
    IReadOnlyList<LivePlayer> Players,
    LiveQuestion? Question,
    LiveReveal? Reveal,
    IReadOnlyList<LeaderboardEntry>? Final);
/// <summary>Answer to an organizer's call on the live hub: Ok, or an error with its code. State is set after joining.</summary>
public sealed record LiveHostResult(bool Ok, ApiError? Error, LiveState? State)
{
    public static LiveHostResult Fail(ApiError error) => new(false, error, null);
    public static LiveHostResult Success(LiveState? state = null) => new(true, null, state);
}

public sealed record LiveJoinResult(bool Ok, ApiError? Error, string? Nickname, Guid? PublicId, LiveState? State)
{
    public static LiveJoinResult Fail(string code, string? suggestion = null) => new(false, ApiError.For(code, suggestion), null, null, null);
    public static LiveJoinResult Success(string nickname, Guid publicId, LiveState state) => new(true, null, nickname, publicId, state);
}

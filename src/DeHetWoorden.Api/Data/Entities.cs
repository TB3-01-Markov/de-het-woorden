using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Api.Data;

public sealed class WordEntity
{
    public int Id { get; set; }
    public required string Text { get; set; }
    public Article Article { get; set; }
    public required string Translation { get; set; }
    public string? Example { get; set; }
    public string? Topic { get; set; }
    public string? RuleTag { get; set; }
    public string? TranslationFr { get; set; }
    public string? TranslationRu { get; set; }
    public string? TranslationUk { get; set; }
    public string? TranslationDe { get; set; }
    public string? TranslationEs { get; set; }
    public string? TranslationAr { get; set; }
    public string? TranslationZh { get; set; }

    // Named arguments: the translations are all strings, so a swapped pair would still compile.
    public Word ToWord() => new(
        Text: Text, Article: Article, Translation: Translation, Example: Example, Topic: Topic, RuleTag: RuleTag,
        TranslationFr: TranslationFr, TranslationRu: TranslationRu, TranslationUk: TranslationUk, TranslationDe: TranslationDe,
        TranslationEs: TranslationEs, TranslationAr: TranslationAr, TranslationZh: TranslationZh);
}

public sealed class ChallengeRoom
{
    public int Id { get; set; }
    public required string Code { get; set; }
    /// <summary>SHA-256 hash of the organizer's secret token (see <see cref="HostTokens"/>).</summary>
    public required string HostTokenHash { get; set; }
    public string? Topic { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public List<ChallengeWord> Words { get; set; } = [];
    public List<Participant> Participants { get; set; } = [];
}

public sealed class ChallengeWord
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public int Order { get; set; }
    public required string Text { get; set; }
    public Article Article { get; set; }
}

public sealed class Participant
{
    /// <summary>Secret id, only known to the participant's device.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Shown on the leaderboard.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    public int RoomId { get; set; }
    public Guid PlayerId { get; set; }
    public required string Nickname { get; set; }
    public int StatusLevel { get; set; }
    public int Score { get; set; }
    public int Correct { get; set; }
    public int Streak { get; set; }
    public long TotalResponseMs { get; set; }
    public int NextIndex { get; set; }
    public int? IssuedIndex { get; set; }
    public DateTime? IssuedAt { get; set; }
    public DateTime JoinedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public bool IsKicked { get; set; }
}

public sealed class Answer
{
    public long Id { get; set; }
    public Guid ParticipantId { get; set; }
    public int Index { get; set; }
    public Article Chosen { get; set; }
    public bool IsCorrect { get; set; }
    public int ResponseMs { get; set; }
    public int Points { get; set; }
    public DateTime AnsweredAt { get; set; }
}

/// <summary>Synced progress of a registered user, stored as JSON (a <see cref="Core.Player.PlayerState"/>).</summary>
public sealed class UserProgress
{
    public required string UserId { get; set; }
    public required string Json { get; set; }
    public DateTime UpdatedAt { get; set; }
}

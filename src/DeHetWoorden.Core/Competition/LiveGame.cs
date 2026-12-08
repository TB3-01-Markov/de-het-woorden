using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Core.Competition;

public enum LivePhase
{
    Lobby,
    Question,
    Reveal,
    Finished
}

public sealed class LiveParticipant
{
    public required Guid PlayerId { get; init; }
    public Guid PublicId { get; } = Guid.NewGuid();
    public required string Nickname { get; init; }
    public int StatusLevel { get; set; }
    public int Score { get; set; }
    public int Streak { get; set; }
    public int Correct { get; set; }
    public long TotalResponseMs { get; set; }
    public bool Connected { get; set; } = true;

    public int AnsweredIndex { get; set; } = -1;
    public bool LastCorrect { get; set; }
    public int LastPoints { get; set; }
}

/// <summary>
/// State of one live competition. Pure logic: time is passed in, and the caller
/// (the server's game service) is responsible for locking and broadcasting.
/// </summary>
public sealed class LiveGame
{
    public const int MaxPlayers = 50;
    public const int TopCount = 5;

    private readonly Dictionary<Guid, LiveParticipant> _players = [];
    private readonly HashSet<Guid> _kicked = [];
    private LiveReveal? _lastReveal;

    public LiveGame(string code, string hostTokenHash, IReadOnlyList<Word> words, int secondsPerWord)
    {
        if (words.Count == 0)
        {
            throw new ArgumentException("A game needs at least one word.", nameof(words));
        }

        Code = code;
        HostTokenHash = hostTokenHash;
        Words = words;
        SecondsPerWord = Math.Clamp(secondsPerWord, CompetitionSettings.MinSecondsPerWord, CompetitionSettings.MaxSecondsPerWord);
    }

    public string Code { get; }
    /// <summary>Hash of the organizer's secret token (the token itself is only on the organizer's device).</summary>
    public string HostTokenHash { get; }
    public IReadOnlyList<Word> Words { get; }
    public int SecondsPerWord { get; }
    public LivePhase Phase { get; private set; } = LivePhase.Lobby;
    public int CurrentIndex { get; private set; } = -1;
    public DateTime QuestionStartedAt { get; private set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public IReadOnlyCollection<LiveParticipant> Players => _players.Values;

    public LiveParticipant? Find(Guid playerId) => _players.GetValueOrDefault(playerId);

    public LiveJoinResult Join(Guid playerId, string nickname, int statusLevel, DateTime now)
    {
        if (_kicked.Contains(playerId))
        {
            return LiveJoinResult.Fail(ErrorCodes.Removed);
        }

        // Reconnect: same device, same nickname, score kept.
        if (_players.TryGetValue(playerId, out var existing))
        {
            existing.Connected = true;
            return LiveJoinResult.Success(existing.Nickname, existing.PublicId, Snapshot(now));
        }

        if (Phase == LivePhase.Finished)
        {
            return LiveJoinResult.Fail(ErrorCodes.GameEnded);
        }

        if (_players.Count >= MaxPlayers)
        {
            return LiveJoinResult.Fail(ErrorCodes.GameFull);
        }

        var nick = Nicknames.Normalize(nickname);
        var error = Nicknames.Validate(nick);
        if (error is not null)
        {
            return LiveJoinResult.Fail(error);
        }

        var names = _players.Values.Select(p => p.Nickname).ToList();
        if (Nicknames.IsTaken(nick, names))
        {
            return LiveJoinResult.Fail(ErrorCodes.NicknameTaken, Nicknames.Suggest(nick, names));
        }

        var participant = new LiveParticipant { PlayerId = playerId, Nickname = nick, StatusLevel = statusLevel };
        _players[playerId] = participant;
        return LiveJoinResult.Success(nick, participant.PublicId, Snapshot(now));
    }

    /// <summary>Removes a player by public id; they cannot join again from the same device.</summary>
    public LiveParticipant? Kick(Guid publicId)
    {
        var p = _players.Values.FirstOrDefault(x => x.PublicId == publicId);
        if (p is null)
        {
            return null;
        }

        _kicked.Add(p.PlayerId);
        _players.Remove(p.PlayerId);
        return p;
    }

    public bool IsKicked(Guid playerId) => _kicked.Contains(playerId);

    public void Start(DateTime now)
    {
        if (Phase != LivePhase.Lobby)
        {
            throw new InvalidOperationException("The game has already started.");
        }

        NextQuestion(now);
    }

    /// <summary>Accepts the first answer of a player while the question is open.</summary>
    public bool Submit(Guid playerId, Article article, DateTime now)
    {
        if (Phase != LivePhase.Question || IsTimeUp(now) || !_players.TryGetValue(playerId, out var p) || p.AnsweredIndex == CurrentIndex)
        {
            return false;
        }

        var responseTime = now - QuestionStartedAt;
        var correct = article == Words[CurrentIndex].Article;
        (p.Streak, p.LastPoints) = CompetitionScoring.Score(correct, responseTime, p.Streak);
        p.LastCorrect = correct;
        p.AnsweredIndex = CurrentIndex;
        p.Score += p.LastPoints;
        p.TotalResponseMs += (long)responseTime.TotalMilliseconds;
        if (correct)
        {
            p.Correct++;
        }

        return true;
    }

    public int AnswerCount => _players.Values.Count(p => p.AnsweredIndex == CurrentIndex);

    public bool AllAnswered => _players.Count > 0 && _players.Values.Where(p => p.Connected).All(p => p.AnsweredIndex == CurrentIndex);

    public bool IsTimeUp(DateTime now) => now - QuestionStartedAt >= TimeSpan.FromSeconds(SecondsPerWord);

    public LiveReveal Reveal()
    {
        if (Phase != LivePhase.Question)
        {
            return _lastReveal ?? throw new InvalidOperationException("No question to reveal.");
        }

        // Players who did not answer lose their streak and get 0 for this word.
        foreach (var p in _players.Values.Where(p => p.AnsweredIndex != CurrentIndex))
        {
            p.Streak = 0;
            p.LastCorrect = false;
            p.LastPoints = 0;
            p.TotalResponseMs += SecondsPerWord * 1000L;
        }

        Phase = LivePhase.Reveal;
        var word = Words[CurrentIndex];
        _lastReveal = new LiveReveal(
            CurrentIndex, word.Article, word.WithArticle,
            _players.Values.Count(p => p.AnsweredIndex == CurrentIndex && p.LastCorrect),
            AnswerCount, Leaderboard().Take(TopCount).ToList());
        return _lastReveal;
    }

    /// <summary>Moves on after a reveal. Returns false when the game is finished.</summary>
    public bool Advance(DateTime now)
    {
        if (CurrentIndex + 1 >= Words.Count)
        {
            Phase = LivePhase.Finished;
            return false;
        }

        NextQuestion(now);
        return true;
    }

    public IReadOnlyList<LeaderboardEntry> Leaderboard() =>
        Ranking.Rank(_players.Values.Select(p =>
            (p.PublicId, p.Nickname, p.StatusLevel, p.Score, p.Correct, p.TotalResponseMs, Phase == LivePhase.Finished)));

    public LivePersonalResult PersonalResult(Guid playerId)
    {
        var p = _players[playerId];
        var rank = Leaderboard().First(e => e.PublicId == p.PublicId).Rank;
        return new LivePersonalResult(CurrentIndex, p.AnsweredIndex == CurrentIndex, p.LastCorrect, p.LastPoints, p.Score, rank, p.Streak);
    }

    public LiveQuestion? Question(DateTime now)
    {
        if (Phase != LivePhase.Question)
        {
            return null;
        }

        var left = Math.Max(0, SecondsPerWord - (now - QuestionStartedAt).TotalSeconds);
        return new LiveQuestion(CurrentIndex, Words.Count, Words[CurrentIndex].Text, SecondsPerWord, left, AnswerCount, _players.Count);
    }

    public LiveState Snapshot(DateTime now) => new(
        Code,
        Phase.ToString(),
        Words.Count,
        _players.Values.OrderBy(p => p.Nickname, StringComparer.OrdinalIgnoreCase)
            .Select(p => new LivePlayer(p.PublicId, p.Nickname, p.StatusLevel, p.Score, p.Connected)).ToList(),
        Question(now),
        Phase == LivePhase.Reveal ? _lastReveal : null,
        Phase == LivePhase.Finished ? Leaderboard() : null);

    private void NextQuestion(DateTime now)
    {
        CurrentIndex++;
        QuestionStartedAt = now;
        Phase = LivePhase.Question;
    }
}

using DeHetWoorden.Api.Data;
using DeHetWoorden.Api.Words;
using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Scoring;
using DeHetWoorden.Core.Words;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Challenges;

/// <summary>
/// Challenges: a room with a fixed list of words that everyone plays whenever they like until it expires.
/// The server keeps the time (when a word was sent, when it was answered), so nobody can fake their speed.
/// </summary>
public sealed class ChallengeService(AppDbContext db, WordPicker wordPicker, TimeProvider clock)
{
    public const int MaxParticipants = 200;
    public static readonly IReadOnlyList<int> DurationsInHours = [1, 24, 168];
    private const int SqliteUniqueConstraint = 2067; // SQLITE_CONSTRAINT_UNIQUE

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<Outcome<CreateChallengeResponse>> CreateAsync(CreateChallengeRequest request)
    {
        if (!CompetitionSettings.WordCounts.Contains(request.WordCount))
        {
            return new ApiError(ErrorCodes.InvalidSettings, "Word count must be 10, 20 or 30.");
        }

        if (!DurationsInHours.Contains(request.DurationHours))
        {
            return new ApiError(ErrorCodes.InvalidSettings, "Duration must be 1, 24 or 168 hours.");
        }

        var words = await wordPicker.PickAsync(request.Topic, request.WordCount);
        if (words.Count == 0)
        {
            return ApiError.For(ErrorCodes.NoWords);
        }

        var now = Now;
        // A challenge keeps its code until the clean-up removes it, so its link still shows the results.
        var keptSince = now - ChallengeCleanup.KeepAfterEnd;
        var takenCodes = await db.Challenges.Where(r => r.ExpiresAt > keptSince).Select(r => r.Code).ToHashSetAsync();
        var code = RoomCodes.Generate(Random.Shared, takenCodes.Contains);

        // Only a challenge that ended longer ago can still hold this code (the daily clean-up has not run yet).
        await db.Challenges.Where(r => r.Code == code).ExecuteDeleteAsync();

        var (hostToken, hostTokenHash) = HostTokens.Create();
        var room = new ChallengeRoom
        {
            Code = code,
            HostTokenHash = hostTokenHash,
            Topic = string.IsNullOrWhiteSpace(request.Topic) ? null : request.Topic,
            CreatedAt = now,
            ExpiresAt = now.AddHours(request.DurationHours),
            Words = words.Select((w, i) => new ChallengeWord { Order = i, Text = w.Text, Article = w.Article }).ToList()
        };
        db.Challenges.Add(room);
        await db.SaveChangesAsync();
        return new CreateChallengeResponse(code, room.ExpiresAt, hostToken);
    }

    public async Task<Outcome<ChallengeInfo>> InfoAsync(string code)
    {
        var room = await FindRoomAsync(code);
        if (room is null)
        {
            return ApiError.For(ErrorCodes.ChallengeNotFound);
        }

        var players = await db.Participants.CountAsync(p => p.RoomId == room.Id && !p.IsKicked);
        var wordCount = await db.ChallengeWords.CountAsync(w => w.RoomId == room.Id);
        return new ChallengeInfo(room.Code, room.Topic, wordCount, room.ExpiresAt, Now >= room.ExpiresAt, players);
    }

    public async Task<Outcome<ChallengeJoinResponse>> JoinAsync(string code, JoinRequest request)
    {
        var room = await FindRoomAsync(code);
        if (room is null)
        {
            return ApiError.For(ErrorCodes.ChallengeNotFound);
        }

        // One read, so "already joined" and "nickname taken" see the same moment:
        // a double tap must not look like a taken nickname.
        var participants = await db.Participants.Where(p => p.RoomId == room.Id).ToListAsync();
        var existing = participants.FirstOrDefault(p => p.PlayerId == request.PlayerId);
        if (existing is not null)
        {
            return Rejoin(existing);
        }

        var now = Now;
        if (now >= room.ExpiresAt)
        {
            return ApiError.For(ErrorCodes.ChallengeEnded);
        }

        var nick = Nicknames.Normalize(request.Nickname);
        if (Nicknames.Validate(nick) is { } nicknameError)
        {
            return ApiError.For(nicknameError);
        }

        var names = participants.Select(p => p.Nickname).ToList();
        if (names.Count >= MaxParticipants)
        {
            return ApiError.For(ErrorCodes.ChallengeFull);
        }

        if (Nicknames.IsTaken(nick, names))
        {
            return ApiError.For(ErrorCodes.NicknameTaken, Nicknames.Suggest(nick, names));
        }

        var participant = new Participant
        {
            RoomId = room.Id,
            PlayerId = request.PlayerId,
            Nickname = nick,
            StatusLevel = Math.Clamp(request.StatusLevel, 1, StatusLevels.All.Count),
            JoinedAt = now
        };
        db.Participants.Add(participant);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraint })
        {
            // Another join with this device or this nickname was saved at the same moment (double tap, two players).
            db.ChangeTracker.Clear();
            var winner = await db.Participants.FirstOrDefaultAsync(p => p.RoomId == room.Id && p.PlayerId == request.PlayerId);
            if (winner is not null)
            {
                return Rejoin(winner);
            }

            names = await db.Participants.Where(p => p.RoomId == room.Id).Select(p => p.Nickname).ToListAsync();
            return ApiError.For(ErrorCodes.NicknameTaken, Nicknames.Suggest(nick, names));
        }

        return new ChallengeJoinResponse(participant.Id, participant.PublicId, nick, 0, 0);

        static Outcome<ChallengeJoinResponse> Rejoin(Participant p) => p.IsKicked
            ? ApiError.For(ErrorCodes.Removed)
            : new ChallengeJoinResponse(p.Id, p.PublicId, p.Nickname, p.NextIndex, p.Score);
    }

    /// <summary>The participant's current word. The clock starts when a word is first sent; asking again does not reset it.</summary>
    public async Task<Outcome<NextWordResponse>> NextAsync(string code, Guid participantId)
    {
        var (room, participant, error) = await LoadParticipantAsync(code, participantId);
        if (error is not null)
        {
            return error;
        }

        var total = await WordCountAsync(room!);
        if (participant!.NextIndex >= total)
        {
            return new NextWordResponse(true, total, total, null);
        }

        var now = Now;
        if (now >= room!.ExpiresAt)
        {
            return ApiError.For(ErrorCodes.ChallengeEnded);
        }

        if (participant.IssuedIndex != participant.NextIndex)
        {
            participant.IssuedIndex = participant.NextIndex;
            participant.IssuedAt = now;
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // An answer for the previous word was saved at the same moment.
                return ApiError.For(ErrorCodes.TryAgain);
            }
        }

        var word = await WordAtAsync(room, participant.NextIndex);
        return new NextWordResponse(false, participant.NextIndex, total, word.Text);
    }

    public async Task<Outcome<ChallengeAnswerResponse>> AnswerAsync(string code, ChallengeAnswerRequest request)
    {
        var (room, participant, error) = await LoadParticipantAsync(code, request.ParticipantId);
        if (error is not null)
        {
            return error;
        }

        if (request.Index != participant!.NextIndex || participant.IssuedIndex != request.Index || participant.IssuedAt is null)
        {
            return ApiError.For(ErrorCodes.NextWordFirst);
        }

        var word = await WordAtAsync(room!, request.Index);
        var total = await WordCountAsync(room!);
        var now = Now;
        var responseTime = now - participant.IssuedAt.Value;
        var correct = request.Article == word.Article;
        var (streak, points) = CompetitionScoring.Score(correct, responseTime, participant.Streak);

        participant.Streak = streak;
        participant.Score += points;
        participant.TotalResponseMs += (long)responseTime.TotalMilliseconds;
        if (correct)
        {
            participant.Correct++;
        }

        participant.NextIndex++;
        participant.IssuedAt = null;
        var finished = participant.NextIndex >= total;
        if (finished)
        {
            participant.FinishedAt = now;
        }

        db.Answers.Add(new Answer
        {
            ParticipantId = participant.Id,
            Index = request.Index,
            Chosen = request.Article,
            IsCorrect = correct,
            ResponseMs = (int)Math.Min(int.MaxValue, responseTime.TotalMilliseconds),
            Points = points,
            AnsweredAt = now
        });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // The same answer arrived twice at the same time (double tap, retry): only the first counts.
            return ApiError.For(ErrorCodes.AlreadyAnswered);
        }

        return new ChallengeAnswerResponse(correct, word.Article, Word.Format(word.Article, word.Text),
            points, participant.Score, participant.Streak, finished);
    }

    public async Task<Outcome<IReadOnlyList<LeaderboardEntry>>> LeaderboardAsync(string code)
    {
        var room = await FindRoomAsync(code);
        if (room is null)
        {
            return ApiError.For(ErrorCodes.ChallengeNotFound);
        }

        var rows = await db.Participants.AsNoTracking()
            .Where(p => p.RoomId == room.Id && !p.IsKicked)
            .Select(p => new { p.PublicId, p.Nickname, p.StatusLevel, p.Score, p.Correct, p.TotalResponseMs, p.FinishedAt })
            .ToListAsync();
        var ranking = Ranking.Rank(rows.Select(p =>
            (p.PublicId, p.Nickname, p.StatusLevel, p.Score, p.Correct, p.TotalResponseMs, p.FinishedAt is not null)));

        // Written out: C# has no implicit conversion from an interface type such as IReadOnlyList.
        return new Outcome<IReadOnlyList<LeaderboardEntry>>(ranking, null);
    }

    /// <summary>The organizer removes a player.</summary>
    /// <returns>true when removed, false when there is no such player.</returns>
    public async Task<Outcome<bool>> RemoveAsync(string code, Guid publicId, string? hostToken)
    {
        var room = await FindRoomAsync(code);
        if (room is null)
        {
            return ApiError.For(ErrorCodes.ChallengeNotFound);
        }

        if (!HostTokens.Matches(hostToken, room.HostTokenHash))
        {
            return ApiError.For(ErrorCodes.HostOnly);
        }

        var participant = await db.Participants.FirstOrDefaultAsync(p => p.RoomId == room.Id && p.PublicId == publicId);
        if (participant is null)
        {
            return false;
        }

        participant.IsKicked = true;
        await db.SaveChangesAsync();
        return true;
    }

    private Task<ChallengeRoom?> FindRoomAsync(string code)
    {
        var normalized = RoomCodes.Normalize(code);
        return db.Challenges.AsNoTracking().FirstOrDefaultAsync(r => r.Code == normalized);
    }

    private async Task<(ChallengeRoom? Room, Participant? Participant, ApiError? Error)> LoadParticipantAsync(string code, Guid participantId)
    {
        var room = await FindRoomAsync(code);
        if (room is null)
        {
            return (null, null, ApiError.For(ErrorCodes.ChallengeNotFound));
        }

        var participant = await db.Participants.FirstOrDefaultAsync(p => p.Id == participantId && p.RoomId == room.Id);
        if (participant is null)
        {
            return (room, null, ApiError.For(ErrorCodes.NotJoined));
        }

        return participant.IsKicked ? (room, participant, ApiError.For(ErrorCodes.Removed)) : (room, participant, null);
    }

    private Task<int> WordCountAsync(ChallengeRoom room) => db.ChallengeWords.CountAsync(w => w.RoomId == room.Id);

    /// <summary>Only the one word that is needed, not the whole list.</summary>
    private Task<ChallengeWord> WordAtAsync(ChallengeRoom room, int index) =>
        db.ChallengeWords.AsNoTracking().FirstAsync(w => w.RoomId == room.Id && w.Order == index);
}

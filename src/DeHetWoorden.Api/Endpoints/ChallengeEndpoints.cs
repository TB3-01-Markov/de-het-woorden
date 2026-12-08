using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Scoring;
using DeHetWoorden.Core.Words;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Endpoints;

/// <summary>Challenges: a room with a fixed list of words that everyone plays whenever they like until it expires.</summary>
public static class ChallengeEndpoints
{
    public const int MaxParticipants = 200;
    private const int SqliteUniqueConstraint = 2067; // SQLITE_CONSTRAINT_UNIQUE
    private static readonly int[] AllowedDurations = [1, 24, 168];

    public static void MapChallengeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/challenges");

        group.MapPost("", async (CreateChallengeRequest request, AppDbContext db, TimeProvider clock) =>
        {
            if (!CompetitionSettings.WordCounts.Contains(request.WordCount))
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidSettings, "Word count must be 10, 20 or 30."));
            if (!AllowedDurations.Contains(request.DurationHours))
                return Results.BadRequest(new ApiError(ErrorCodes.InvalidSettings, "Duration must be 1, 24 or 168 hours."));

            var words = await PickWordsAsync(db, request.Topic, request.WordCount);
            if (words.Count == 0)
                return Results.BadRequest(ApiError.For(ErrorCodes.NoWords));

            var now = clock.GetUtcNow().UtcDateTime;
            var activeCodes = await db.Challenges.Where(r => r.ExpiresAt > now).Select(r => r.Code).ToListAsync();
            var code = RoomCodes.Generate(Random.Shared, c => activeCodes.Contains(c));

            // Codes are reused after expiry: free the old row first.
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
            return Results.Ok(new CreateChallengeResponse(code, room.ExpiresAt, hostToken));
        }).RequireRateLimiting(RateLimitSetup.CreateRoom);

        group.MapGet("/{code}", async (string code, AppDbContext db, TimeProvider clock) =>
        {
            var room = await FindRoomAsync(db, code);
            if (room is null) return Results.NotFound(ApiError.For(ErrorCodes.ChallengeNotFound));

            var now = clock.GetUtcNow().UtcDateTime;
            var count = await db.Participants.CountAsync(p => p.RoomId == room.Id && !p.IsKicked);
            var wordCount = await db.ChallengeWords.CountAsync(w => w.RoomId == room.Id);
            return Results.Ok(new ChallengeInfo(room.Code, room.Topic, wordCount, room.ExpiresAt, now >= room.ExpiresAt, count));
        });

        group.MapPost("/{code}/join", async (string code, JoinRequest request, AppDbContext db, TimeProvider clock) =>
        {
            var room = await FindRoomAsync(db, code);
            if (room is null) return Results.NotFound(ApiError.For(ErrorCodes.ChallengeNotFound));

            // One read, so "already joined" and "nickname taken" see the same moment:
            // a double tap must not look like a taken nickname.
            var participants = await db.Participants.Where(p => p.RoomId == room.Id).ToListAsync();
            var existing = participants.FirstOrDefault(p => p.PlayerId == request.PlayerId);
            if (existing is not null) return Rejoin(existing);

            var now = clock.GetUtcNow().UtcDateTime;
            if (now >= room.ExpiresAt) return Results.Json(ApiError.For(ErrorCodes.ChallengeEnded), statusCode: StatusCodes.Status410Gone);

            var nick = Nicknames.Normalize(request.Nickname);
            var error = Nicknames.Validate(nick);
            if (error is not null) return Results.BadRequest(ApiError.For(error));

            var names = participants.Select(p => p.Nickname).ToList();
            if (names.Count >= MaxParticipants) return Results.BadRequest(ApiError.For(ErrorCodes.ChallengeFull));
            if (Nicknames.IsTaken(nick, names))
                return Results.Conflict(ApiError.For(ErrorCodes.NicknameTaken, Nicknames.Suggest(nick, names)));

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
                if (winner is not null) return Rejoin(winner);
                names = await db.Participants.Where(p => p.RoomId == room.Id).Select(p => p.Nickname).ToListAsync();
                return Results.Conflict(ApiError.For(ErrorCodes.NicknameTaken, Nicknames.Suggest(nick, names)));
            }

            return Results.Ok(new ChallengeJoinResponse(participant.Id, participant.PublicId, nick, 0, 0));

            static IResult Rejoin(Participant p) => p.IsKicked
                ? Results.Json(ApiError.For(ErrorCodes.Removed), statusCode: StatusCodes.Status403Forbidden)
                : Results.Ok(new ChallengeJoinResponse(p.Id, p.PublicId, p.Nickname, p.NextIndex, p.Score));
        }).RequireRateLimiting(RateLimitSetup.JoinRoom);

        group.MapPost("/{code}/next", async (string code, NextWordRequest request, AppDbContext db, TimeProvider clock) =>
        {
            var (room, participant, problem) = await LoadAsync(db, code, request.ParticipantId);
            if (problem is not null) return problem;

            var words = await db.ChallengeWords.Where(w => w.RoomId == room!.Id).OrderBy(w => w.Order).ToListAsync();
            if (participant!.NextIndex >= words.Count)
                return Results.Ok(new NextWordResponse(true, words.Count, words.Count, null));

            var now = clock.GetUtcNow().UtcDateTime;
            if (now >= room!.ExpiresAt)
                return Results.Json(ApiError.For(ErrorCodes.ChallengeEnded), statusCode: StatusCodes.Status410Gone);

            // The clock starts when the word is first sent. Asking again does not reset it.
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
                    return Results.Conflict(ApiError.For(ErrorCodes.TryAgain));
                }
            }

            return Results.Ok(new NextWordResponse(false, participant.NextIndex, words.Count, words[participant.NextIndex].Text));
        });

        group.MapPost("/{code}/answer", async (string code, ChallengeAnswerRequest request, AppDbContext db, TimeProvider clock) =>
        {
            var (room, participant, problem) = await LoadAsync(db, code, request.ParticipantId);
            if (problem is not null) return problem;

            if (request.Index != participant!.NextIndex || participant.IssuedIndex != request.Index || participant.IssuedAt is null)
                return Results.Conflict(ApiError.For(ErrorCodes.NextWordFirst));

            var words = await db.ChallengeWords.Where(w => w.RoomId == room!.Id).OrderBy(w => w.Order).ToListAsync();
            var word = words[request.Index];
            var now = clock.GetUtcNow().UtcDateTime;
            var responseTime = now - participant.IssuedAt.Value;
            var correct = request.Article == word.Article;

            participant.Streak = correct ? participant.Streak + 1 : 0;
            var points = ScoreCalculator.Calculate(correct, responseTime, participant.Streak, wasMissedBefore: false);
            participant.Score += points;
            participant.TotalResponseMs += (long)responseTime.TotalMilliseconds;
            if (correct) participant.Correct++;
            participant.NextIndex++;
            participant.IssuedAt = null;
            var finished = participant.NextIndex >= words.Count;
            if (finished) participant.FinishedAt = now;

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
                return Results.Conflict(ApiError.For(ErrorCodes.AlreadyAnswered));
            }

            return Results.Ok(new ChallengeAnswerResponse(correct, word.Article, Word.Format(word.Article, word.Text), points, participant.Score, participant.Streak, finished));
        });

        group.MapGet("/{code}/leaderboard", async (string code, AppDbContext db) =>
        {
            var room = await FindRoomAsync(db, code);
            if (room is null) return Results.NotFound(ApiError.For(ErrorCodes.ChallengeNotFound));

            var rows = await db.Participants.AsNoTracking()
                .Where(p => p.RoomId == room.Id && !p.IsKicked)
                .Select(p => new { p.PublicId, p.Nickname, p.StatusLevel, p.Score, p.Correct, p.TotalResponseMs, p.FinishedAt })
                .ToListAsync();
            return Results.Ok(Ranking.Rank(rows.Select(p =>
                (p.PublicId, p.Nickname, p.StatusLevel, p.Score, p.Correct, p.TotalResponseMs, p.FinishedAt is not null))));
        });

        group.MapDelete("/{code}/participants/{publicId:guid}", async (string code, Guid publicId, HttpRequest request, AppDbContext db) =>
        {
            var room = await FindRoomAsync(db, code);
            if (room is null) return Results.NotFound(ApiError.For(ErrorCodes.ChallengeNotFound));
            if (!HostTokens.Matches(request.Headers[HostTokens.Header], room.HostTokenHash))
                return Results.Json(ApiError.For(ErrorCodes.HostOnly), statusCode: StatusCodes.Status403Forbidden);

            var participant = await db.Participants.FirstOrDefaultAsync(p => p.RoomId == room.Id && p.PublicId == publicId);
            if (participant is null) return Results.NotFound();
            participant.IsKicked = true;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    internal static async Task<List<Word>> PickWordsAsync(AppDbContext db, string? topic, int count)
    {
        var query = db.Words.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(topic))
        {
            var t = topic.Trim().ToLowerInvariant();
            query = query.Where(w => w.Topic == t);
        }

        var all = await query.ToListAsync();
        return all.OrderBy(_ => Random.Shared.Next()).Take(count).Select(w => w.ToWord()).ToList();
    }

    private static Task<ChallengeRoom?> FindRoomAsync(AppDbContext db, string code)
    {
        var normalized = RoomCodes.Normalize(code);
        return db.Challenges.AsNoTracking().FirstOrDefaultAsync(r => r.Code == normalized);
    }

    private static async Task<(ChallengeRoom? Room, Participant? Participant, IResult? Problem)> LoadAsync(AppDbContext db, string code, Guid participantId)
    {
        var room = await FindRoomAsync(db, code);
        if (room is null) return (null, null, Results.NotFound(ApiError.For(ErrorCodes.ChallengeNotFound)));

        var participant = await db.Participants.FirstOrDefaultAsync(p => p.Id == participantId && p.RoomId == room.Id);
        if (participant is null) return (room, null, Results.NotFound(ApiError.For(ErrorCodes.NotJoined)));
        if (participant.IsKicked)
            return (room, participant, Results.Json(ApiError.For(ErrorCodes.Removed), statusCode: StatusCodes.Status403Forbidden));

        return (room, participant, null);
    }
}

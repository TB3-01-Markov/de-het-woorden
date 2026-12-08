using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Endpoints;

public static class WordEndpoints
{
    public static void MapWordEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/words", async (AppDbContext db) =>
            await db.Words.AsNoTracking().OrderBy(w => w.Text).Select(w => ToDto(w)).ToListAsync());

        var admin = app.MapGroup("/api/admin").RequireAuthorization(AuthSetup.AdminPolicy);

        admin.MapGet("/check", () => Results.Ok());

        admin.MapPost("/words", async (WordDto dto, AppDbContext db) =>
        {
            var error = Validate(dto);
            if (error is not null) return HttpOutcomes.Error(new ApiError(ErrorCodes.WordInvalid, error));
            if (await db.Words.AnyAsync(w => w.Text == dto.Text.Trim()))
                return HttpOutcomes.Error(new ApiError(ErrorCodes.WordExists, $"\"{dto.Text}\" already exists."));

            var entity = new WordEntity { Text = "", Translation = "" };
            Apply(entity, dto);
            db.Words.Add(entity);
            await db.SaveChangesAsync();
            return Results.Created($"/api/admin/words/{entity.Id}", ToDto(entity));
        });

        admin.MapPut("/words/{id:int}", async (int id, WordDto dto, AppDbContext db) =>
        {
            var entity = await db.Words.FindAsync(id);
            if (entity is null) return Results.NotFound();
            var error = Validate(dto);
            if (error is not null) return HttpOutcomes.Error(new ApiError(ErrorCodes.WordInvalid, error));
            if (await db.Words.AnyAsync(w => w.Id != id && w.Text == dto.Text.Trim()))
                return HttpOutcomes.Error(new ApiError(ErrorCodes.WordExists, $"\"{dto.Text}\" already exists."));

            Apply(entity, dto);
            await db.SaveChangesAsync();
            return Results.Ok(ToDto(entity));
        });

        admin.MapDelete("/words/{id:int}", async (int id, AppDbContext db) =>
        {
            var deleted = await db.Words.Where(w => w.Id == id).ExecuteDeleteAsync();
            return deleted == 0 ? Results.NotFound() : Results.NoContent();
        });

        admin.MapPost("/words/import", async (ImportWordsRequest request, AppDbContext db) =>
        {
            var existing = (await db.Words.Select(w => w.Text).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var skipped = new List<string>();
            var errors = new List<string>();
            var added = 0;

            var lines = request.Csv.Replace("\r", "").Split('\n');
            for (var i = 1; i < lines.Length; i++) // line 0 is the header
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;

                Word word;
                try
                {
                    word = WordCsvParser.Parse("header\n" + line).Single();
                }
                catch (FormatException ex)
                {
                    errors.Add($"Line {i + 1}: {ex.Message.Replace("Line 2: ", "")}");
                    continue;
                }

                if (!existing.Add(word.Text))
                {
                    skipped.Add(word.Text);
                    continue;
                }

                db.Words.Add(new WordEntity
                {
                    Text = word.Text,
                    Article = word.Article,
                    Translation = word.Translation,
                    Example = word.Example,
                    Topic = word.Topic,
                    RuleTag = word.RuleTag,
                    TranslationFr = word.TranslationFr,
                    TranslationRu = word.TranslationRu,
                    TranslationUk = word.TranslationUk,
                    TranslationDe = word.TranslationDe,
                    TranslationEs = word.TranslationEs,
                    TranslationAr = word.TranslationAr,
                    TranslationZh = word.TranslationZh
                });
                added++;
            }

            await db.SaveChangesAsync();
            return Results.Ok(new ImportWordsResponse(added, skipped, errors));
        });
    }

    private static WordDto ToDto(WordEntity w) => new(
        Id: w.Id, Text: w.Text, Article: w.Article, Translation: w.Translation, Example: w.Example, Topic: w.Topic, RuleTag: w.RuleTag,
        TranslationFr: w.TranslationFr, TranslationRu: w.TranslationRu, TranslationUk: w.TranslationUk, TranslationDe: w.TranslationDe,
        TranslationEs: w.TranslationEs, TranslationAr: w.TranslationAr, TranslationZh: w.TranslationZh);

    private static string? Validate(WordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Text) || dto.Text.Trim().Length > 60) return "Word is required (max 60 characters).";
        if (new[] { dto.Text, dto.Translation, dto.Example, dto.Topic, dto.TranslationFr, dto.TranslationRu, dto.TranslationUk, dto.TranslationDe,
                dto.TranslationEs, dto.TranslationAr, dto.TranslationZh }
            .Any(v => v?.Contains(';') == true)) return "Fields cannot contain ';'.";
        if (string.IsNullOrWhiteSpace(dto.Translation)) return "Translation is required.";
        if (!Enum.IsDefined(dto.Article)) return "Article must be de or het.";
        return null;
    }

    private static void Apply(WordEntity e, WordDto dto)
    {
        e.Text = dto.Text.Trim();
        e.Article = dto.Article;
        e.Translation = dto.Translation.Trim();
        e.Example = Blank(dto.Example);
        e.Topic = Blank(dto.Topic)?.ToLowerInvariant();
        e.RuleTag = Blank(dto.RuleTag);
        e.TranslationFr = Blank(dto.TranslationFr);
        e.TranslationRu = Blank(dto.TranslationRu);
        e.TranslationUk = Blank(dto.TranslationUk);
        e.TranslationDe = Blank(dto.TranslationDe);
        e.TranslationEs = Blank(dto.TranslationEs);
        e.TranslationAr = Blank(dto.TranslationAr);
        e.TranslationZh = Blank(dto.TranslationZh);
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

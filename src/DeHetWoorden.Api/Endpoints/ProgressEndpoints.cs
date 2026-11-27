using System.Security.Claims;
using System.Text.Json;
using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Player;

namespace DeHetWoorden.Api.Endpoints;

/// <summary>Progress sync for registered users: the server keeps one merged copy (US-30, US-31).</summary>
public static class ProgressEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void MapProgressEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/progress").RequireAuthorization();

        group.MapGet("", async (ClaimsPrincipal user, AppDbContext db) =>
        {
            var stored = await db.UserProgress.FindAsync(UserId(user));
            return stored is null ? Results.NoContent() : Results.Text(stored.Json, "application/json");
        });

        // The client sends its local copy; the server merges it with the stored one and returns the result.
        group.MapPut("", async (PlayerState local, ClaimsPrincipal user, AppDbContext db, TimeProvider clock) =>
        {
            var userId = UserId(user);
            var stored = await db.UserProgress.FindAsync(userId);
            var merged = stored is null
                ? local
                : ProgressMerger.Merge(JsonSerializer.Deserialize<PlayerState>(stored.Json, Json)!, local);

            var json = JsonSerializer.Serialize(merged, Json);
            if (stored is null)
            {
                db.UserProgress.Add(new UserProgress { UserId = userId, Json = json, UpdatedAt = clock.GetUtcNow().UtcDateTime });
            }
            else
            {
                stored.Json = json;
                stored.UpdatedAt = clock.GetUtcNow().UtcDateTime;
            }

            await db.SaveChangesAsync();
            return Results.Text(json, "application/json");
        });
    }

    private static string UserId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("No user id.");
}

using DeHetWoorden.Api;
using DeHetWoorden.Api.Challenges;
using DeHetWoorden.Api.Data;
using DeHetWoorden.Api.Endpoints;
using DeHetWoorden.Api.Live;
using DeHetWoorden.Api.Words;
using DeHetWoorden.Core.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Hosting platforms may start the published app from another folder (e.g. /app instead of /app/out).
// When the published wwwroot sits next to the app, use that folder as content root so the site is found.
var appFolder = AppContext.BaseDirectory;
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = Directory.Exists(Path.Combine(appFolder, "wwwroot")) ? appFolder : null
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=dehetwoorden.db"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<LiveGameService>();
builder.Services.AddScoped<WordPicker>();
builder.Services.AddScoped<ChallengeService>();
builder.Services.AddHostedService<ChallengeCleanup>(); // removes challenges 30 days after they ended
builder.Services.AddSignalR();
builder.AddAppAuth();
builder.AddAppRateLimiting();

builder.Services.AddOpenApi(); // built-in OpenAPI document (.NET 9+), served at /openapi/v1.json

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DbSeeder.InitializeAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    await AdminSeeder.EnsureAdminAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "De of Het? API"));
    app.UseWebAssemblyDebugging();
}

app.UseForwardedHeaders();
app.UseSecurityHeaders();

// The API also serves the Blazor WebAssembly client.
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapGroup("/api/auth").MapIdentityApi<IdentityUser>().RequireRateLimiting(RateLimitSetup.Auth);
app.MapWordEndpoints();
app.MapChallengeEndpoints();
app.MapLiveEndpoints();
app.MapProgressEndpoints();
app.MapQrEndpoints();
app.MapHub<LiveHub>("/" + Protocol.LiveHubPath);

app.MapFallbackToFile("index.html");

app.Run();

/// <summary>Exposed for integration tests (WebApplicationFactory).</summary>
public partial class Program;

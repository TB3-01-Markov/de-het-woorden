using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Player;
using DeHetWoorden.Core.Words;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace DeHetWoorden.Tests.Api;

public class AccountApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private sealed record Token(string AccessToken, string RefreshToken, int ExpiresIn);

    private const string Password = "geheim123";

    private static async Task<HttpResponseMessage> RegisterAsync(HttpClient http, string email, string password = Password) =>
        await http.PostAsJsonAsync("/api/auth/register", new { email, password });

    private static async Task<HttpClient?> LoginAsync(HttpClient http, string email, string password = Password)
    {
        var login = await http.PostAsJsonAsync("/api/auth/login", new { email, password });
        if (!login.IsSuccessStatusCode) return null;
        var token = await login.Content.ReadFromJsonAsync<Token>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return http;
    }

    private async Task<HttpClient> NewUserAsync(string email)
    {
        var http = factory.CreateClient();
        var register = await RegisterAsync(http, email);
        Assert.True(register.IsSuccessStatusCode, await register.Content.ReadAsStringAsync());
        return (await LoginAsync(http, email))!;
    }

    [Fact]
    public async Task Progress_RequiresLogin()
    {
        var response = await factory.CreateClient().GetAsync("/api/progress");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Progress_FromTwoDevices_IsMerged()
    {
        var http = await NewUserAsync("anna@example.com");
        var now = DateTime.UtcNow;

        var laptop = new PlayerState { TotalScore = 200 };
        laptop.ProgressFor("huis").RecordAnswer(true, now);
        laptop.Medals["vuurvogel"] = 1;
        var phone = new PlayerState { TotalScore = 350 };
        phone.ProgressFor("deur").RecordAnswer(false, now);

        Assert.Equal(HttpStatusCode.NoContent, (await http.GetAsync("/api/progress")).StatusCode);
        await http.PutAsJsonAsync("/api/progress", laptop);
        var merged = await (await http.PutAsJsonAsync("/api/progress", phone)).Content.ReadFromJsonAsync<PlayerState>();
        var stored = await http.GetFromJsonAsync<PlayerState>("/api/progress");

        Assert.Equal(350, merged!.TotalScore);
        Assert.Equal(laptop.PlayerId, merged.PlayerId);
        Assert.True(merged.Words.ContainsKey("huis"));
        Assert.True(merged.Words.ContainsKey("deur"));
        Assert.Equal(1, merged.Medals["vuurvogel"]);
        Assert.Equal(350, stored!.TotalScore);
    }

    [Fact]
    public async Task AdminEmail_CannotBeRegistered_ByAnyoneElse()
    {
        // REVIEW.md item 2: the admin account exists from startup, so its e-mail cannot be claimed.
        var response = await RegisterAsync(factory.CreateClient(), ApiFactory.AdminEmail, "attacker-123");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(await LoginAsync(factory.CreateClient(), ApiFactory.AdminEmail, "attacker-123"));
    }

    [Fact]
    public async Task Admin_CanEditWords_OthersCannot()
    {
        var user = await NewUserAsync("bram@example.com");
        var admin = (await LoginAsync(factory.CreateClient(), ApiFactory.AdminEmail, ApiFactory.AdminPassword))!;
        var word = new WordDto(0, "tafelkleed", Article.Het, "tablecloth", null, "huis", null, TranslationDe: "Tischdecke");

        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/check")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/check")).StatusCode);

        var forbidden = await user.PostAsJsonAsync("/api/admin/words", word);
        var created = await admin.PostAsJsonAsync("/api/admin/words", word);
        var duplicate = await admin.PostAsJsonAsync("/api/admin/words", word);
        var import = await (await admin.PostAsJsonAsync("/api/admin/words/import",
            new ImportWordsRequest("text;article;translation;example;topic;rule;fr;ru;uk;de\nlamp;de;lamp;;huis;;lampe;лампа;лампа;Lampe\nhuis;het;house\nfoo;den;bar"))).Content.ReadFromJsonAsync<ImportWordsResponse>();
        var words = await user.GetFromJsonAsync<List<WordDto>>("/api/words");

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(1, import!.Added);
        Assert.Equal(["huis"], import.SkippedDuplicates);
        Assert.Single(import.Errors);
        Assert.Contains(words!, w => w is { Text: "tafelkleed", TranslationDe: "Tischdecke" });
        Assert.Contains(words!, w => w is { Text: "lamp", TranslationDe: "Lampe" });
    }

    [Fact]
    public async Task WithoutAdminPassword_NobodyIsAdmin_AndAnEarlierSquatterIsLockedOutOnceConfigured()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dhw-admin-{Guid.NewGuid():N}.db");
        try
        {
            // 1. Admin not configured: someone registers the future admin e-mail. They must not be admin.
            await using (var noAdmin = Factory(path, password: null))
            {
                var http = noAdmin.CreateClient();
                Assert.True((await RegisterAsync(http, ApiFactory.AdminEmail, "squatter-123")).IsSuccessStatusCode);
                var squatter = (await LoginAsync(http, ApiFactory.AdminEmail, "squatter-123"))!;
                Assert.Equal(HttpStatusCode.Forbidden, (await squatter.GetAsync("/api/admin/check")).StatusCode);
            }

            // 2. Admin configured: the configured password wins, the squatter's password stops working.
            await using var withAdmin = Factory(path, ApiFactory.AdminPassword);
            Assert.Null(await LoginAsync(withAdmin.CreateClient(), ApiFactory.AdminEmail, "squatter-123"));
            var admin = (await LoginAsync(withAdmin.CreateClient(), ApiFactory.AdminEmail, ApiFactory.AdminPassword))!;
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/check")).StatusCode);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }

    private static WebApplicationFactory<Program> Factory(string dbPath, string? password) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:Default", $"Data Source={dbPath}");
            b.UseSetting("Admin:Email", ApiFactory.AdminEmail);
            b.UseSetting("Admin:Password", password ?? "");
        });
}

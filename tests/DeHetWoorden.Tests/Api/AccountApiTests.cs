using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Player;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests.Api;

public class AccountApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private sealed record Token(string AccessToken, string RefreshToken, int ExpiresIn);

    private async Task<HttpClient> LoginAsync(string email)
    {
        var http = factory.CreateClient();
        var register = await http.PostAsJsonAsync("/api/auth/register", new { email, password = "geheim123" });
        Assert.True(register.IsSuccessStatusCode, await register.Content.ReadAsStringAsync());
        var login = await http.PostAsJsonAsync("/api/auth/login", new { email, password = "geheim123" });
        var token = await login.Content.ReadFromJsonAsync<Token>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return http;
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
        var http = await LoginAsync("anna@example.com");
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
    public async Task Admin_CanEditWords_OthersCannot()
    {
        var user = await LoginAsync("bram@example.com");
        var admin = await LoginAsync(ApiFactory.AdminEmail);
        var word = new WordDto(0, "tafelkleed", Article.Het, "tablecloth", null, "huis", null);

        var forbidden = await user.PostAsJsonAsync("/api/admin/words", word);
        var created = await admin.PostAsJsonAsync("/api/admin/words", word);
        var duplicate = await admin.PostAsJsonAsync("/api/admin/words", word);
        var import = await (await admin.PostAsJsonAsync("/api/admin/words/import",
            new ImportWordsRequest("text;article;translation\nlamp;de;lamp\nhuis;het;house\nfoo;den;bar"))).Content.ReadFromJsonAsync<ImportWordsResponse>();
        var words = await user.GetFromJsonAsync<List<WordDto>>("/api/words");

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(1, import!.Added);
        Assert.Equal(["huis"], import.SkippedDuplicates);
        Assert.Single(import.Errors);
        Assert.Contains(words!, w => w.Text == "tafelkleed");
        Assert.Contains(words!, w => w.Text == "lamp");
    }
}

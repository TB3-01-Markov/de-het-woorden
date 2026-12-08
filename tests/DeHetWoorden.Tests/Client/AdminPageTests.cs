using System.Net;
using System.Text.Json;
using Bunit;
using DeHetWoorden.Client.Pages;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests.Client;

/// <summary>The admin word table: opening a word for editing and saving it sends back exactly the same fields.</summary>
public class AdminPageTests : ClientTestBase
{
    private static readonly WordDto Word = new(
        Id: 7, Text: "kopje", Article: Article.Het, Translation: "en-cup", Example: "Example cup.", Topic: "keuken", RuleTag: "-je",
        TranslationFr: "fr-cup", TranslationRu: "ru-cup", TranslationUk: "uk-cup", TranslationDe: "de-cup",
        TranslationEs: "es-cup", TranslationAr: "ar-cup", TranslationZh: "zh-cup");

    public AdminPageTests()
    {
        // A logged-in admin: the token is in localStorage, the server says yes to the admin check.
        JSInterop.Setup<string?>("dhw.get", "dhw.auth").SetResult(
            """{"email":"admin@example.com","accessToken":"a","refreshToken":"r","expiresAt":"2099-01-01T00:00:00Z"}""");
        Server.On(HttpMethod.Get, "api/admin/check", _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        Server.OnJson(HttpMethod.Get, "api/words", new List<WordDto> { Word });
        Server.OnJson(HttpMethod.Put, $"api/admin/words/{Word.Id}", Word);
    }

    [Fact]
    public void EditAndSave_SendsEveryTranslationBackInItsPlace()
    {
        var page = Render<Admin>();
        page.WaitForElement(".words-table tbody tr button.btn.tiny").Click(); // "Edit" on the only word

        page.Find("tr.editing button.btn.primary").Click(); // "Save" without changes

        page.WaitForAssertion(() => Assert.Contains(Server.Requests, r => r.Method == HttpMethod.Put), TimeSpan.FromSeconds(3));
        var sent = JsonSerializer.Deserialize<WordDto>(Server.Requests.Single(r => r.Method == HttpMethod.Put).Body!, JsonSerializerOptions.Web);
        Assert.Equal(Word, sent);
    }
}

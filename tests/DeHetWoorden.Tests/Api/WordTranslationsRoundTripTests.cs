using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Api;

/// <summary>
/// A word with eight different translations goes through every mapping: admin API → database → GET /api/words
/// → Word, and the same through the CSV import. Each field has its own value, so a swapped or lost field shows.
/// </summary>
public class WordTranslationsRoundTripTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static WordDto Sample(string text, string tag) => new(
        Id: 0, Text: text, Article: Article.Het, Translation: $"en-{tag}", Example: $"Example {tag}.", Topic: "keuken", RuleTag: "-je",
        TranslationFr: $"fr-{tag}", TranslationRu: $"ru-{tag}", TranslationUk: $"uk-{tag}", TranslationDe: $"de-{tag}",
        TranslationEs: $"es-{tag}", TranslationAr: $"ar-{tag}", TranslationZh: $"zh-{tag}");

    [Fact]
    public async Task AdminCreateAndUpdate_KeepEveryTranslationInItsPlace()
    {
        var admin = await AdminAsync();

        var created = await admin.PostAsJsonAsync("/api/admin/words", Sample("kopje", "cup"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<WordDto>())!.Id;
        await AssertEverywhereAsync(Sample("kopje", "cup") with { Id = id });

        var updated = await admin.PutAsJsonAsync($"/api/admin/words/{id}", Sample("kopje", "mug") with { Id = id });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        await AssertEverywhereAsync(Sample("kopje", "mug") with { Id = id });
    }

    [Fact]
    public async Task CsvImport_KeepsEveryColumnInItsPlace()
    {
        var admin = await AdminAsync();
        var csv = "text;article;translation;example;topic;rule;fr;ru;uk;de;es;ar;zh\n" +
                  "lepeltje;het;en-spoon;Example spoon.;keuken;-je;fr-spoon;ru-spoon;uk-spoon;de-spoon;es-spoon;ar-spoon;zh-spoon";

        var import = await (await admin.PostAsJsonAsync("/api/admin/words/import", new ImportWordsRequest(csv)))
            .Content.ReadFromJsonAsync<ImportWordsResponse>();

        Assert.Equal(1, import!.Added);
        var id = (await factory.CreateClient().GetFromJsonAsync<List<WordDto>>("/api/words"))!.Single(w => w.Text == "lepeltje").Id;
        await AssertEverywhereAsync(Sample("lepeltje", "spoon") with { Id = id });
    }

    /// <summary>The same values in the database row, in GET /api/words, and in the Word built from either.</summary>
    private async Task AssertEverywhereAsync(WordDto expected)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var entity = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Words.AsNoTracking().SingleAsync(w => w.Id == expected.Id);
        var dto = (await factory.CreateClient().GetFromJsonAsync<List<WordDto>>("/api/words"))!.Single(w => w.Id == expected.Id);

        Assert.Equal(expected, dto);
        Assert.Equal(expected.ToWord(), entity.ToWord());
        Assert.Equal(expected.ToWord(), dto.ToWord());
        Assert.Equal(
            ["en-", "fr-", "ru-", "uk-", "de-", "es-", "ar-", "zh-"],
            new[] { entity.Translation, entity.TranslationFr, entity.TranslationRu, entity.TranslationUk, entity.TranslationDe,
                entity.TranslationEs, entity.TranslationAr, entity.TranslationZh }.Select(t => t![..3]));
    }

    private async Task<HttpClient> AdminAsync()
    {
        var http = factory.CreateClient();
        var login = await http.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });
        var token = await login.Content.ReadFromJsonAsync<TokenResponse>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return http;
    }

    private sealed record TokenResponse(string AccessToken);
}

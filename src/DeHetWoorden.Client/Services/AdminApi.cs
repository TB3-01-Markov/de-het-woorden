using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Client.Services;

public sealed class AdminApi(AuthService auth, WordService words)
{
    public async Task<List<WordDto>> WordsAsync()
    {
        var response = await auth.SendAsync(new HttpRequestMessage(HttpMethod.Get, "api/words"));
        return response is { IsSuccessStatusCode: true } ? (await response.Content.ReadFromJsonAsync<List<WordDto>>())! : [];
    }

    public Task<string?> CreateAsync(WordDto word) => SendAsync(HttpMethod.Post, "api/admin/words", word);
    public Task<string?> UpdateAsync(WordDto word) => SendAsync(HttpMethod.Put, $"api/admin/words/{word.Id}", word);
    public Task<string?> DeleteAsync(int id) => SendAsync(HttpMethod.Delete, $"api/admin/words/{id}", null);

    public async Task<(ImportWordsResponse? Result, string? Error)> ImportAsync(string csv)
    {
        var response = await auth.SendAsync(new HttpRequestMessage(HttpMethod.Post, "api/admin/words/import")
        {
            Content = JsonContent.Create(new ImportWordsRequest(csv))
        });
        words.Invalidate();
        if (response is null) return (null, "Please log in again.");
        if (!response.IsSuccessStatusCode) return (null, await AuthService.ErrorTextAsync(response));
        return (await response.Content.ReadFromJsonAsync<ImportWordsResponse>(), null);
    }

    private async Task<string?> SendAsync(HttpMethod method, string url, object? body)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body);
        var response = await auth.SendAsync(request);
        words.Invalidate();
        if (response is null) return "Please log in again.";
        return response.IsSuccessStatusCode ? null : await AuthService.ErrorTextAsync(response);
    }
}

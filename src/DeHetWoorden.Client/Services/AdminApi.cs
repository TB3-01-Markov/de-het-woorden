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

    /// <returns>null on success, otherwise the error.</returns>
    public Task<ApiError?> CreateAsync(WordDto word) => SendAsync(HttpMethod.Post, "api/admin/words", word);
    public Task<ApiError?> UpdateAsync(WordDto word) => SendAsync(HttpMethod.Put, $"api/admin/words/{word.Id}", word);
    public Task<ApiError?> DeleteAsync(int id) => SendAsync(HttpMethod.Delete, $"api/admin/words/{id}", null);

    public async Task<(ImportWordsResponse? Result, ApiError? Error)> ImportAsync(string csv)
    {
        var response = await auth.SendAsync(new HttpRequestMessage(HttpMethod.Post, "api/admin/words/import")
        {
            Content = JsonContent.Create(new ImportWordsRequest(csv))
        });
        words.Invalidate();
        if (response is null) return (null, ApiError.For(ErrorCodes.LoginAgain));
        if (!response.IsSuccessStatusCode) return (null, await AuthService.ErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<ImportWordsResponse>(), null);
    }

    private async Task<ApiError?> SendAsync(HttpMethod method, string url, object? body)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body);
        var response = await auth.SendAsync(request);
        words.Invalidate();
        if (response is null) return ApiError.For(ErrorCodes.LoginAgain);
        return response.IsSuccessStatusCode ? null : await AuthService.ErrorAsync(response);
    }
}

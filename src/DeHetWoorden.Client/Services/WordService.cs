using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Client.Services;

/// <summary>
/// Words from the server, cached in localStorage so training works offline.
/// Falls back to the word list built into the app.
/// </summary>
public sealed class WordService(HttpClient http, Browser browser)
{
    private const string Key = "dhw.words";
    private IReadOnlyList<Word>? _words;

    public async Task<IReadOnlyList<Word>> GetAsync()
    {
        if (_words is not null) return _words;

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var fresh = await http.GetFromJsonAsync<List<WordDto>>("api/words", cts.Token);
            if (fresh is { Count: > 0 })
            {
                await browser.SetJsonAsync(Key, fresh);
                return _words = fresh.Select(w => w.ToWord()).ToList();
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or NotSupportedException or System.Text.Json.JsonException)
        {
            // Offline or server unavailable: use the cache below.
        }

        var cached = await browser.GetJsonAsync<List<WordDto>>(Key);
        _words = cached is { Count: > 0 } ? cached.Select(w => w.ToWord()).ToList() : DefaultWords.All;
        return _words;
    }

    public async Task<IReadOnlyList<string>> TopicsAsync() =>
        (await GetAsync()).Where(w => w.Topic is not null).Select(w => w.Topic!).Distinct().Order().ToList();

    public void Invalidate() => _words = null;
}

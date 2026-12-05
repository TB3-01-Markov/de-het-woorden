using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Player;

namespace DeHetWoorden.Client.Services;

/// <summary>Optional account (ASP.NET Core Identity bearer tokens) and progress sync.</summary>
public sealed class AuthService(HttpClient http, Browser browser, PlayerStore store, DeHetWoorden.Client.I18n.Loc loc)
{
    private const string Key = "dhw.auth";
    private AuthToken? _token;
    private bool _loaded;

    public event Action? Changed;

    public string? Email => _token?.Email;
    public bool IsLoggedIn => _token is not null;
    public DateTime? LastSync { get; private set; }

    public async Task InitializeAsync()
    {
        if (_loaded) return;
        _token = await browser.GetJsonAsync<AuthToken>(Key);
        _loaded = true;
    }

    public async Task<string?> RegisterAsync(string email, string password)
    {
        var response = await http.PostAsJsonAsync("api/auth/register", new { email, password });
        if (!response.IsSuccessStatusCode) return await ErrorTextAsync(response);
        return await LoginAsync(email, password);
    }

    public async Task<string?> LoginAsync(string email, string password)
    {
        var response = await http.PostAsJsonAsync("api/auth/login", new { email, password });
        if (response.StatusCode == HttpStatusCode.Unauthorized) return loc["account.wrongLogin"];
        if (!response.IsSuccessStatusCode) return await ErrorTextAsync(response);

        await StoreAsync(email, (await response.Content.ReadFromJsonAsync<TokenResponse>())!);
        await SyncAsync();
        return null;
    }

    public async Task LogoutAsync()
    {
        _token = null;
        await browser.RemoveAsync(Key);
        Changed?.Invoke();
    }

    /// <summary>Uploads local progress, gets the merged copy back (US-30, US-31). Returns false when offline or logged out.</summary>
    public async Task<bool> SyncAsync()
    {
        if (!IsLoggedIn) return false;
        try
        {
            var local = await store.LoadAsync();
            using var request = new HttpRequestMessage(HttpMethod.Put, "api/progress") { Content = JsonContent.Create(local) };
            var response = await SendAsync(request);
            if (response is null || !response.IsSuccessStatusCode) return false;

            var merged = await response.Content.ReadFromJsonAsync<PlayerState>(Browser.Json);
            if (merged is null) return false;
            await store.ReplaceAsync(merged);
            LastSync = DateTime.Now;
            Changed?.Invoke();
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            // Offline, a timeout, or a proxy page instead of JSON: try again at the next sync.
            return false;
        }
    }

    public async Task<bool> IsAdminAsync()
    {
        if (!IsLoggedIn) return false;
        try
        {
            var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, "api/admin/check"));
            return response?.IsSuccessStatusCode == true;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    /// <summary>Sends a request with the bearer token, refreshing it once if it has expired.</summary>
    public async Task<HttpResponseMessage?> SendAsync(HttpRequestMessage request)
    {
        await InitializeAsync();
        if (_token is null) return null;

        if (_token.ExpiresAt <= DateTime.UtcNow.AddSeconds(30) && !await RefreshAsync()) return null;

        var clone = await CloneAsync(request);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token!.AccessToken);
        var response = await http.SendAsync(request);
        if (response.StatusCode != HttpStatusCode.Unauthorized || !await RefreshAsync()) return response;

        clone.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token!.AccessToken);
        return await http.SendAsync(clone);
    }

    private async Task<bool> RefreshAsync()
    {
        if (_token is null) return false;
        var response = await http.PostAsJsonAsync("api/auth/refresh", new { refreshToken = _token.RefreshToken });
        if (!response.IsSuccessStatusCode)
        {
            await LogoutAsync();
            return false;
        }

        await StoreAsync(_token.Email, (await response.Content.ReadFromJsonAsync<TokenResponse>())!);
        return true;
    }

    private async Task StoreAsync(string email, TokenResponse t)
    {
        _token = new AuthToken(email, t.AccessToken, t.RefreshToken, DateTime.UtcNow.AddSeconds(t.ExpiresIn));
        await browser.SetJsonAsync(Key, _token);
        Changed?.Invoke();
    }

    private static async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);
        if (request.Content is not null)
        {
            var bytes = await request.Content.ReadAsByteArrayAsync();
            clone.Content = new ByteArrayContent(bytes);
            foreach (var h in request.Content.Headers) clone.Content.Headers.TryAddWithoutValidation(h.Key, h.Value);
        }

        return clone;
    }

    internal static async Task<string> ErrorTextAsync(HttpResponseMessage response) => (await ErrorAsync(response)).Error;

    /// <summary>Reads an error response: our ApiError (with code), or Identity's validation problem details.</summary>
    internal static async Task<ApiError> ErrorAsync(HttpResponseMessage response)
    {
        try
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            if (root.TryGetProperty("code", out var code) && root.TryGetProperty("error", out var error))
            {
                return new ApiError(code.GetString() ?? ErrorCodes.Unknown, error.GetString() ?? "",
                    root.TryGetProperty("suggestion", out var s) ? s.GetString() : null);
            }

            if (root.TryGetProperty("errors", out var errors))
            {
                return new ApiError(ErrorCodes.Unknown,
                    string.Join(" ", errors.EnumerateObject().SelectMany(e => e.Value.EnumerateArray().Select(v => v.GetString()))));
            }

            if (root.TryGetProperty("title", out var title)) return new ApiError(ErrorCodes.Unknown, title.GetString() ?? "");
        }
        catch (JsonException)
        {
        }

        return new ApiError(ErrorCodes.Unknown, $"Something went wrong ({(int)response.StatusCode}).");
    }

    private sealed record TokenResponse(string AccessToken, string RefreshToken, int ExpiresIn);
    private sealed record AuthToken(string Email, string AccessToken, string RefreshToken, DateTime ExpiresAt);
}

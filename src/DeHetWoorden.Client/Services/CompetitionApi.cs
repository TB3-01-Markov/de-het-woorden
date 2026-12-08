using System.Net;
using System.Net.Http.Json;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Client.Services;

public sealed record ApiResult<T>(T? Value, ApiError? Error, HttpStatusCode Status)
{
    public bool Ok => Error is null && Value is not null;
}

/// <summary>Remembers which rooms this device joined (secret participant ids) and hosts.</summary>
public sealed record RoomMembership(Guid ParticipantId, Guid PublicId, string Nickname);

public sealed class CompetitionApi(HttpClient http, Browser browser)
{
    private const string RoomsKey = "dhw.rooms";
    private const string HostsKey = "dhw.hosts";

    public Task<ApiResult<CreateChallengeResponse>> CreateChallengeAsync(CreateChallengeRequest r) => PostAsync<CreateChallengeResponse>("api/challenges", r);
    public Task<ApiResult<ChallengeInfo>> ChallengeAsync(string code) => GetAsync<ChallengeInfo>($"api/challenges/{code}");
    public Task<ApiResult<ChallengeJoinResponse>> JoinChallengeAsync(string code, JoinRequest r) => PostAsync<ChallengeJoinResponse>($"api/challenges/{code}/join", r);
    public Task<ApiResult<NextWordResponse>> NextAsync(string code, Guid participantId) => PostAsync<NextWordResponse>($"api/challenges/{code}/next", new NextWordRequest(participantId));
    public Task<ApiResult<ChallengeAnswerResponse>> AnswerAsync(string code, Guid participantId, int index, Article article) =>
        PostAsync<ChallengeAnswerResponse>($"api/challenges/{code}/answer", new ChallengeAnswerRequest(participantId, index, article));
    public Task<ApiResult<List<LeaderboardEntry>>> LeaderboardAsync(string code) => GetAsync<List<LeaderboardEntry>>($"api/challenges/{code}/leaderboard");

    public async Task<bool> RemoveFromChallengeAsync(string code, Guid publicId, string hostToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/challenges/{code}/participants/{publicId}");
        request.Headers.Add(Protocol.HostTokenHeader, hostToken);
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    public Task<ApiResult<CreateLiveResponse>> CreateLiveAsync(CreateLiveRequest r) => PostAsync<CreateLiveResponse>("api/live", r);

    public async Task<bool> LiveExistsAsync(string code)
    {
        try
        {
            return (await http.GetAsync($"api/live/{code}")).IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    /// <param name="joinUrl">The full join link as the browser sees it, e.g. https://site/c/HET-4821.</param>
    public static string QrUrl(string joinUrl) => $"api/qr?url={Uri.EscapeDataString(joinUrl)}";

    public async Task<RoomMembership?> MembershipAsync(string code) =>
        (await browser.GetJsonAsync<Dictionary<string, RoomMembership>>(RoomsKey))?.GetValueOrDefault(code.ToUpperInvariant());

    public async Task SaveMembershipAsync(string code, RoomMembership membership)
    {
        var all = await browser.GetJsonAsync<Dictionary<string, RoomMembership>>(RoomsKey) ?? [];
        all[code.ToUpperInvariant()] = membership;
        await browser.SetJsonAsync(RoomsKey, all);
    }

    // Host tokens prove "I created this room". Challenges and live games have separate keys,
    // because the same code can be used by one of each.
    public Task<string?> ChallengeHostTokenAsync(string code) => HostTokenAsync(RoomKeys.ChallengeHost(code));
    public Task SaveChallengeHostTokenAsync(string code, string token) => SaveHostTokenAsync(RoomKeys.ChallengeHost(code), token);
    public Task<string?> LiveHostTokenAsync(string code) => HostTokenAsync(RoomKeys.LiveHost(code));
    public Task SaveLiveHostTokenAsync(string code, string token) => SaveHostTokenAsync(RoomKeys.LiveHost(code), token);

    private async Task<string?> HostTokenAsync(string key) =>
        (await browser.GetJsonAsync<Dictionary<string, string>>(HostsKey))?.GetValueOrDefault(key.ToUpperInvariant());

    private async Task SaveHostTokenAsync(string key, string token)
    {
        var all = await browser.GetJsonAsync<Dictionary<string, string>>(HostsKey) ?? [];
        all[key.ToUpperInvariant()] = token;
        await browser.SetJsonAsync(HostsKey, all);
    }

    private async Task<ApiResult<T>> GetAsync<T>(string url)
    {
        try
        {
            return await ReadAsync<T>(await http.GetAsync(url));
        }
        catch (HttpRequestException)
        {
            return Offline<T>();
        }
    }

    private async Task<ApiResult<T>> PostAsync<T>(string url, object body)
    {
        try
        {
            return await ReadAsync<T>(await http.PostAsJsonAsync(url, body));
        }
        catch (HttpRequestException)
        {
            return Offline<T>();
        }
    }

    private static async Task<ApiResult<T>> ReadAsync<T>(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return new ApiResult<T>(await response.Content.ReadFromJsonAsync<T>(), null, response.StatusCode);
        }

        ApiError? error = null;
        try
        {
            error = await response.Content.ReadFromJsonAsync<ApiError>();
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
        }

        return new ApiResult<T>(default, error ?? new ApiError(ErrorCodes.Unknown, $"Something went wrong ({(int)response.StatusCode})."), response.StatusCode);
    }

    private static ApiResult<T> Offline<T>() =>
        new(default, ApiError.For(ErrorCodes.Offline), HttpStatusCode.ServiceUnavailable);
}

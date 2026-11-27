using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DeHetWoorden.Client.Services;

/// <summary>Typed wrapper around wwwroot/js/app.js.</summary>
public sealed class Browser(IJSRuntime js)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public ValueTask<string?> GetAsync(string key) => js.InvokeAsync<string?>("dhw.get", key);
    public ValueTask<bool> SetAsync(string key, string value) => js.InvokeAsync<bool>("dhw.set", key, value);
    public ValueTask RemoveAsync(string key) => js.InvokeVoidAsync("dhw.remove", key);

    public async Task<T?> GetJsonAsync<T>(string key)
    {
        var json = await GetAsync(key);
        if (string.IsNullOrEmpty(json)) return default;
        try
        {
            return JsonSerializer.Deserialize<T>(json, Json);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    public async Task SetJsonAsync<T>(string key, T value) => await SetAsync(key, JsonSerializer.Serialize(value, Json));

    public ValueTask<bool> CanSpeakAsync() => js.InvokeAsync<bool>("dhw.canSpeak");
    public ValueTask<bool> SpeakAsync(string text) => js.InvokeAsync<bool>("dhw.speak", text);
    public ValueTask<bool> CanShareAsync() => js.InvokeAsync<bool>("dhw.canShare");
    public ValueTask<bool> ShareAsync(string title, string url) => js.InvokeAsync<bool>("dhw.share", title, url);
    public ValueTask<bool> CopyAsync(string text) => js.InvokeAsync<bool>("dhw.copy", text);
    public ValueTask<string> OriginAsync() => js.InvokeAsync<string>("dhw.origin");
    public ValueTask FocusAsync(ElementReference element) => js.InvokeVoidAsync("dhw.focus", element);
    public ValueTask VibrateAsync(int ms) => js.InvokeVoidAsync("dhw.vibrate", ms);
}

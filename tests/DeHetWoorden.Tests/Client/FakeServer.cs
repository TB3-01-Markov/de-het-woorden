using System.Net;
using System.Net.Http.Json;

namespace DeHetWoorden.Tests.Client;

/// <summary>Answers the client's HTTP calls from a table of routes; everything else is 404 (so words come from the built-in list).</summary>
public sealed class FakeServer : HttpMessageHandler
{
    private readonly List<(HttpMethod Method, string Path, Func<HttpRequestMessage, Task<HttpResponseMessage>> Respond)> _routes = [];

    public List<(HttpMethod Method, string Path, string? Body)> Requests { get; } = [];

    public void On(HttpMethod method, string path, Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) =>
        _routes.Add((method, path, respond));

    public void OnJson<T>(HttpMethod method, string path, T body, HttpStatusCode status = HttpStatusCode.OK) =>
        On(method, path, _ => Task.FromResult(Json(body, status)));

    public static HttpResponseMessage Json<T>(T body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(body) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath.TrimStart('/');
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request.Method, path, body));
        var route = _routes.LastOrDefault(r => r.Method == request.Method && string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase));
        return route.Respond is null ? new HttpResponseMessage(HttpStatusCode.NotFound) : await route.Respond(request);
    }
}

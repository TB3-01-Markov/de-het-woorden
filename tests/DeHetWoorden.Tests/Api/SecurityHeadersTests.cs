namespace DeHetWoorden.Tests.Api;

/// <summary>Every response carries the basic protection headers — API answers, errors and the app itself.</summary>
public class SecurityHeadersTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("/api/health")]
    [InlineData("/api/challenges/NOPE-000")] // 404
    [InlineData("/c/ABC-123")]               // a page of the app
    public async Task Responses_CarryTheHeaders(string path)
    {
        var response = await factory.CreateClient().GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal("nosniff", Single(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", Single(response, "X-Frame-Options"));
        Assert.Equal("strict-origin-when-cross-origin", Single(response, "Referrer-Policy"));
    }

    private static string Single(HttpResponseMessage response, string name) =>
        Assert.Single(response.Headers.GetValues(name));
}

using System.Text.RegularExpressions;
using QRCoder;

namespace DeHetWoorden.Api.Endpoints;

public static partial class QrEndpoints
{
    public static void MapQrEndpoints(this IEndpointRouteBuilder app)
    {
        // QR code (SVG) for a join link, e.g. /api/qr?url=https://example.org/c/HET-4821
        // The browser sends the full link: behind a hosting proxy the server only sees its internal
        // host name and plain http, which would put a wrong address in the QR code.
        app.MapGet("/api/qr", (string url) =>
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                || !string.IsNullOrEmpty(uri.Query)
                || !string.IsNullOrEmpty(uri.Fragment)
                || !string.IsNullOrEmpty(uri.UserInfo)
                || !JoinPath().IsMatch(uri.AbsolutePath))
            {
                return Results.BadRequest();
            }

            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(uri.AbsoluteUri, QRCodeGenerator.ECCLevel.M);
            var svg = new SvgQRCode(data).GetGraphic(8);
            return Results.Text(svg, "image/svg+xml");
        });
    }

    // Only join links of this app: /c/CODE (challenge) or /l/CODE (live game).
    [GeneratedRegex(@"/(c|l)/[A-Za-z]{2,3}-\d{4}$")]
    private static partial Regex JoinPath();
}

using System.Text.RegularExpressions;
using QRCoder;

namespace DeHetWoorden.Api.Endpoints;

public static partial class QrEndpoints
{
    public static void MapQrEndpoints(this IEndpointRouteBuilder app)
    {
        // QR code (SVG) for a join link on this site, e.g. /api/qr?path=/c/HET-4821
        app.MapGet("/api/qr", (string path, HttpRequest request) =>
        {
            if (!JoinPath().IsMatch(path))
            {
                return Results.BadRequest();
            }

            var url = $"{request.Scheme}://{request.Host}{request.PathBase}{path}";
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
            var svg = new SvgQRCode(data).GetGraphic(8);
            return Results.Text(svg, "image/svg+xml");
        });
    }

    [GeneratedRegex(@"^/(c|l)/[A-Za-z]{2,3}-\d{4}$")]
    private static partial Regex JoinPath();
}

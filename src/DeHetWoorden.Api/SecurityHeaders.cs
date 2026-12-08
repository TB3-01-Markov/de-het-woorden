namespace DeHetWoorden.Api;

/// <summary>
/// Basic protection headers on every response. There is no Content-Security-Policy:
/// Blazor WebAssembly needs 'wasm-unsafe-eval', and a wrong policy would break the app silently.
/// </summary>
public static class SecurityHeaders
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";               // a file is only what its type says
            headers.XFrameOptions = "DENY";                         // no one can put the site in a frame (clickjacking)
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin"; // links to other sites don't get the room path
            await next(context);
        });
}

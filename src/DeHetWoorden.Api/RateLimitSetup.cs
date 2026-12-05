using System.Threading.RateLimiting;
using DeHetWoorden.Core.Contracts;
using Microsoft.AspNetCore.HttpOverrides;

namespace DeHetWoorden.Api;

/// <summary>Limits from the "RateLimits" configuration section. Defaults leave room for a whole class behind one school IP.</summary>
public sealed class RateLimitOptions
{
    public bool Enabled { get; set; } = true;

    /// <summary>New challenges and live games per IP per 10 minutes.</summary>
    public int CreateRoomPer10Minutes { get; set; } = 20;

    /// <summary>Joining rooms per IP per minute.</summary>
    public int JoinPerMinute { get; set; } = 120;

    /// <summary>Register / login / refresh requests per IP per 10 minutes.</summary>
    public int AuthPer10Minutes { get; set; } = 60;

    /// <summary>Live games kept in memory at the same time.</summary>
    public int MaxLiveGames { get; set; } = 200;
}

public static class RateLimitSetup
{
    public const string CreateRoom = "create-room";
    public const string JoinRoom = "join-room";
    public const string Auth = "auth";

    public static void AddAppRateLimiting(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection("RateLimits").Get<RateLimitOptions>() ?? new RateLimitOptions();
        builder.Services.AddSingleton(options);

        // Behind the hosting proxy every request comes from the proxy's address. Take the client
        // address from X-Forwarded-For instead; ForwardLimit = 1 uses only the entry the proxy added,
        // so values a client puts there itself are ignored.
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.ForwardLimit = 1;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
        });

        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = (context, token) => new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                new ApiError("Too many requests. Please wait a moment and try again."), token));

            limiter.AddPolicy(CreateRoom, http => PerIp(http, options, options.CreateRoomPer10Minutes, TimeSpan.FromMinutes(10)));
            limiter.AddPolicy(JoinRoom, http => PerIp(http, options, options.JoinPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(Auth, http => PerIp(http, options, options.AuthPer10Minutes, TimeSpan.FromMinutes(10)));
        });
    }

    private static RateLimitPartition<string> PerIp(HttpContext http, RateLimitOptions options, int permits, TimeSpan window)
    {
        if (!options.Enabled)
        {
            return RateLimitPartition.GetNoLimiter("disabled");
        }

        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0
        });
    }
}

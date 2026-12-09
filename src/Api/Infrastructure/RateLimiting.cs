using System.Security.Claims;
using System.Threading.RateLimiting;

namespace RentalPlatform.Api.Infrastructure;

/// <summary>Settings bound from "RateLimits": requests per minute.</summary>
public sealed class RateLimitOptions
{
    /// <summary>Per client IP, for sign-up / sign-in / password reset.</summary>
    public int AuthPerMinute { get; set; } = 10;

    /// <summary>Per user, for creating listings, messages, viewings and reports.</summary>
    public int WritesPerMinute { get; set; } = 30;

    /// <summary>Per client IP, for smart search (each request may call a paid language model).</summary>
    public int SmartSearchPerMinute { get; set; } = 10;
}

internal static class RateLimiting
{
    public const string AuthPolicy = "auth";
    public const string WritesPolicy = "writes";
    public const string SmartSearchPolicy = "smart-search";

    public static IServiceCollection AddPlatformRateLimiting(this IServiceCollection services, RateLimitOptions options)
    {
        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            limiter.AddPolicy(AuthPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => Window(options.AuthPerMinute)));

            limiter.AddPolicy(WritesPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
                http.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? http.Connection.RemoteIpAddress?.ToString()
                    ?? "anonymous",
                _ => Window(options.WritesPerMinute)));

            limiter.AddPolicy(SmartSearchPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => Window(options.SmartSearchPerMinute)));
        });
        return services;
    }

    private static FixedWindowRateLimiterOptions Window(int permitsPerMinute) => new()
    {
        PermitLimit = permitsPerMinute,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
    };

}

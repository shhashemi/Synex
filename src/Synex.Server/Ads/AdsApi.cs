using System.Threading.RateLimiting;
using Synex.Server.Data;

namespace Synex.Server.Ads;

/// <summary>
/// Open to signed-out clients. Events carry no user; the address is used for
/// rate limiting only, so the counts are indicative, not billing-grade.
/// </summary>
public static class AdsApi
{
    private const string TrackPolicy = "ad-events";

    public static IServiceCollection AddAdsApi(this IServiceCollection services)
    {
        services.AddScoped<AdsService>();

        // Generous, because a whole gaming cafe shares one address.
        services.AddRateLimiter(options => options.AddPolicy(TrackPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(10) })));

        return services;
    }

    public static void MapAdsApi(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ads");

        // Ads are shown for all accounts; a token is neither needed nor read here.
        group.MapGet("/", async (AdsService ads, CancellationToken cancellationToken) =>
            Results.Ok(await ads.ListAsync(cancellationToken)));

        group.MapPost("/{id:guid}/impression", async (Guid id, AdsService ads, CancellationToken cancellationToken) =>
            await ads.TrackAsync(id, AdEventType.Impression, cancellationToken) ? Results.NoContent() : Results.NotFound())
            .RequireRateLimiting(TrackPolicy);

        group.MapPost("/{id:guid}/click", async (Guid id, AdsService ads, CancellationToken cancellationToken) =>
            await ads.TrackAsync(id, AdEventType.Click, cancellationToken) ? Results.NoContent() : Results.NotFound())
            .RequireRateLimiting(TrackPolicy);
    }
}

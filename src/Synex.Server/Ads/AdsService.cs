using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;
using Synex.Server.Plans;
using Synex.Shared.Ads;

namespace Synex.Server.Ads;

/// <summary>Serves the running ads and counts what happened to them.</summary>
public sealed class AdsService(SynexDbContext db, TimeProvider time)
{
    /// <summary>Only HTTPS: the client downloads the image and opens the target.</summary>
    public static bool IsSafeUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.UserInfo.Length == 0;

    /// <summary>The running ads; none for a signed-in user whose plan hides them.</summary>
    public async Task<IReadOnlyList<AdResponse>> ListAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        if (userId is { } id
            && await db.GetEffectivePlanAsync(id, time.GetUtcNow(), cancellationToken) is { Plan.ShowsAds: false })
        {
            return [];
        }

        var ads = await Running()
            .OrderBy(a => a.Title)
            .Select(a => new AdResponse(a.Id, a.Title, a.ImageUrl, a.TargetUrl))
            .ToListAsync(cancellationToken);

        return ads.Where(a => IsSafeUrl(a.ImageUrl) && IsSafeUrl(a.TargetUrl)).ToList();
    }

    /// <summary>Returns false, recording nothing, if the ad is not running.</summary>
    public async Task<bool> TrackAsync(Guid adId, AdEventType type, CancellationToken cancellationToken = default)
    {
        if (!await Running().AnyAsync(a => a.Id == adId, cancellationToken))
        {
            return false;
        }

        db.AdEvents.Add(new AdEvent { AdId = adId, Type = type, OccurredAtUtc = time.GetUtcNow() });
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private IQueryable<Ad> Running()
    {
        var now = time.GetUtcNow();

        return db.Ads.AsNoTracking().Where(a => a.IsActive
            && (a.StartsAtUtc == null || a.StartsAtUtc <= now)
            && (a.EndsAtUtc == null || a.EndsAtUtc > now));
    }
}

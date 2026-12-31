using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Synex.Shared.Ads;
using Synex.Shared.Plans;

namespace Synex.Core.Online;

/// <summary>
/// The ads for Synex's own window: what to show (nothing for a plan without
/// ads), a small offline cache of the list and images, and event tracking.
/// Every failure results in fewer ads, never in an error.
/// </summary>
public sealed class AdFeed(
    SynexApiClient api, HttpClient images, string cacheDirectory, TimeProvider time)
{
    public const int MaxImageBytes = 512 * 1024;

    /// <summary>Cached ads older than this are not shown; they may have ended.</summary>
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromDays(7);

    private sealed record Cache(
        bool AdFree, DateTimeOffset? AdFreeUntilUtc, DateTimeOffset FetchedAtUtc, List<AdResponse>? Ads);

    private string StatePath => Path.Combine(cacheDirectory, "ads.json");

    public static bool IsSafeUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.UserInfo.Length == 0;

    public async Task<IReadOnlyList<AdResponse>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var cache = ReadCache();
        var now = time.GetUtcNow();
        var adFree = false;
        DateTimeOffset? adFreeUntil = null;

        if (await api.IsSignedInAsync(cancellationToken))
        {
            // The plan is asked first: this authorized call renews an expired
            // token, while the public ad list would treat it as signed out.
            var plan = await api.GetAsync<EntitlementsResponse>("api/entitlements", cancellationToken);
            if (plan.Value is { } entitlements)
            {
                adFree = !entitlements.ShowsAds;
                adFreeUntil = entitlements.ExpiresAtUtc;
            }
            else if (plan.Error != ApiError.Unauthorized && cache is not null)
            {
                // Offline: the last known plan still applies.
                adFree = cache.AdFree && (cache.AdFreeUntilUtc is not { } until || until > now);
                adFreeUntil = cache.AdFreeUntilUtc;
            }
        }

        if (adFree)
        {
            WriteCache(new Cache(true, adFreeUntil, now, []));
            return [];
        }

        var signedIn = await api.IsSignedInAsync(cancellationToken);
        var response = signedIn
            ? await api.GetAsync<List<AdResponse>>("api/ads", cancellationToken)
            : await api.GetPublicAsync<List<AdResponse>>("api/ads", cancellationToken);

        if (response.Value is { } fresh)
        {
            var ads = Safe(fresh);
            WriteCache(new Cache(false, null, now, ads));
            PruneImages(ads);
            return ads;
        }

        return cache is { Ads: { } cached } && now - cache.FetchedAtUtc < CacheLifetime ? Safe(cached) : [];
    }

    /// <summary>The ad's image from the cache or the network; null if unavailable or too large.</summary>
    public async Task<byte[]?> GetImageAsync(AdResponse ad, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ad);

        if (!IsSafeUrl(ad.ImageUrl))
        {
            return null;
        }

        var path = ImagePath(ad.ImageUrl);
        try
        {
            if (File.Exists(path))
            {
                return await File.ReadAllBytesAsync(path, cancellationToken);
            }

            using var response = await images.GetAsync(
                ad.ImageUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxImageBytes)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var buffer = new byte[MaxImageBytes + 1];
            var length = await stream.ReadAtLeastAsync(
                buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken);
            if (length > MaxImageBytes)
            {
                return null;
            }

            var bytes = buffer[..length];
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, bytes, cancellationToken);
            return bytes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or HttpRequestException
            || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null;
        }
    }

    public Task TrackImpressionAsync(Guid adId, CancellationToken cancellationToken = default) =>
        api.PostPublicAsync($"api/ads/{adId}/impression", cancellationToken);

    public Task TrackClickAsync(Guid adId, CancellationToken cancellationToken = default) =>
        api.PostPublicAsync($"api/ads/{adId}/click", cancellationToken);

    private static List<AdResponse> Safe(IEnumerable<AdResponse> ads) =>
        ads.Where(a => a is not null && IsSafeUrl(a.ImageUrl) && IsSafeUrl(a.TargetUrl)).ToList();

    // The name comes from a hash, so a server URL never shapes a local path.
    private string ImagePath(string url) => Path.Combine(
        cacheDirectory, "images", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url))));

    private Cache? ReadCache()
    {
        try
        {
            return File.Exists(StatePath)
                ? JsonSerializer.Deserialize<Cache>(File.ReadAllText(StatePath))
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private void WriteCache(Cache cache)
    {
        try
        {
            Directory.CreateDirectory(cacheDirectory);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(cache));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Only offline display depends on the cache.
        }
    }

    private void PruneImages(IEnumerable<AdResponse> ads)
    {
        var directory = Path.Combine(cacheDirectory, "images");
        try
        {
            if (!Directory.Exists(directory))
            {
                return;
            }

            var keep = ads.Select(a => ImagePath(a.ImageUrl)).ToHashSet(StringComparer.Ordinal);
            foreach (var path in Directory.EnumerateFiles(directory).Where(p => !keep.Contains(p)))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Tried again on the next refresh.
        }
    }
}

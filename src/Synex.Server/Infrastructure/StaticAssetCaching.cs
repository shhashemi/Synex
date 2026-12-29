namespace Synex.Server.Infrastructure;

/// <summary>
/// Cache-Control values for static files served from wwwroot (W8 performance pass).
/// Assets linked with asp-append-version carry a "v" query key that changes whenever
/// the file's content does, so those can be cached for a year as immutable; anything
/// requested without it (fonts, favicon, images) keeps a short cache instead, since
/// there is no cache-busting mechanism to invalidate it sooner.
/// </summary>
public static class StaticAssetCaching
{
    public static string CacheControlFor(bool hasVersionQuery) =>
        hasVersionQuery ? "public,max-age=31536000,immutable" : "public,max-age=604800";
}

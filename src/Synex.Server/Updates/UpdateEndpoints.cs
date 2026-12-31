using Synex.Shared.Updates;

namespace Synex.Server.Updates;

public static class UpdateEndpoints
{
    public static IServiceCollection AddUpdatesApi(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var store = new UpdateStore(configuration, environment.ContentRootPath);
        if (store.GetVersionPolicy() is null)
        {
            throw new InvalidOperationException("Updates:MinimumVersion must look like 1.2.3.");
        }

        return services.AddSingleton(store);
    }

    /// <summary>Anonymous on purpose: outdated or signed-out clients must still update.</summary>
    public static IEndpointRouteBuilder MapUpdatesApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(UpdateRoutes.VersionPolicy, (UpdateStore store, HttpResponse response) =>
        {
            response.Headers.CacheControl = "no-cache";
            return store.GetVersionPolicy() is { } policy
                ? Results.Ok(policy)
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        });

        endpoints.MapMethods(
            UpdateRoutes.Feed + "/{fileName}",
            [HttpMethods.Get, HttpMethods.Head],
            (string fileName, UpdateStore store, HttpResponse response) =>
            {
                if (store.Find(fileName) is not { } file)
                {
                    return Results.NotFound();
                }

                // Setup and portable files keep their names between releases,
                // so everything is revalidated instead of cached blindly.
                response.Headers.CacheControl = "no-cache";
                return TypedResults.PhysicalFile(
                    file.FullPath,
                    file.ContentType,
                    fileDownloadName: file.IsFeed ? null : fileName,
                    lastModified: File.GetLastWriteTimeUtc(file.FullPath),
                    enableRangeProcessing: true);
            });

        return endpoints;
    }
}

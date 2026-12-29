using Microsoft.AspNetCore.Diagnostics;

namespace Synex.Server.Errors;

/// <summary>
/// Friendly 404/500 pages for people in a browser. Requests that do not ask
/// for HTML (the desktop client and the APIs) keep their original responses.
/// </summary>
public static class ErrorPages
{
    /// <summary>Call before the middleware whose failures should be covered.</summary>
    public static void UseErrorPages(this WebApplication app)
    {
        // Must sit on the main pipeline: branches (UseWhen) cannot re-route.
        app.UseStatusCodePagesWithReExecute("/error/{0}");

        app.Use(async (HttpContext context, RequestDelegate next) =>
        {
            var wantsHtml = context.Request.Headers.Accept.ToString()
                .Contains("text/html", StringComparison.OrdinalIgnoreCase);
            if (!wantsHtml && context.Features.Get<IStatusCodePagesFeature>() is { } statusPages)
            {
                statusPages.Enabled = false;
            }

            // Development keeps the detailed exception page.
            if (!wantsHtml || app.Environment.IsDevelopment())
            {
                await next(context);
                return;
            }

            try
            {
                await next(context);
            }
            catch (Exception exception) when (!context.Response.HasStarted)
            {
                app.Logger.LogError(exception, "Unhandled error on {Path}.", context.Request.Path);

                // The empty 500 is then filled in by the status code pages.
                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            }
        });
    }
}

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
        app.UseWhen(WantsHtml, branch =>
        {
            // Development keeps the detailed exception page.
            if (!app.Environment.IsDevelopment())
            {
                branch.UseExceptionHandler("/error/500");
            }

            branch.UseStatusCodePagesWithReExecute("/error/{0}");
        });
    }

    private static bool WantsHtml(HttpContext context) =>
        context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);
}

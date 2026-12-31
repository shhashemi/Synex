using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;

namespace Synex.Server.Admin;

/// <summary>The <c>Admin</c> configuration section.</summary>
public sealed class AdminOptions
{
    public string[] Emails { get; set; } = [];
}

/// <summary>Who may use the panel: a configured address or a user flagged in the database.</summary>
public sealed class AdminAccess(SynexDbContext db, AdminOptions options)
{
    public async Task<bool> IsAdminAsync(string? email, CancellationToken cancellationToken = default)
    {
        var address = email?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(address))
        {
            return false;
        }

        return options.Emails.Contains(address, StringComparer.OrdinalIgnoreCase)
            || await db.Users.AnyAsync(u => u.Email == address && u.IsAdmin, cancellationToken);
    }
}

/// <summary>
/// The panel signs in with an email code and keeps its own cookie, so app
/// tokens open nothing here and the cookie opens nothing in the API.
/// </summary>
public static class AdminAuth
{
    public const string Scheme = "AdminCookie";
    public const string Policy = "Admin";
    public const string LoginPolicy = "admin-login";

    public static IServiceCollection AddAdminPanel(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddSingleton(configuration.GetSection("Admin").Get<AdminOptions>() ?? new AdminOptions());
        services.AddScoped<AdminAccess>();
        services.AddScoped<AdminData>();

        services.AddAuthentication().AddCookie(Scheme, options =>
        {
            options.LoginPath = "/Admin/Login";
            options.AccessDeniedPath = "/Admin/Login";
            options.ExpireTimeSpan = TimeSpan.FromHours(1);
            options.Cookie.Name = "synex-admin";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;

            // Checked on every request, so removing an admin takes effect at once.
            options.Events.OnValidatePrincipal = async context =>
            {
                var access = context.HttpContext.RequestServices.GetRequiredService<AdminAccess>();
                if (!await access.IsAdminAsync(context.Principal?.FindFirstValue(ClaimTypes.Email)))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(Scheme);
                }
            };
        });

        services.AddAuthorization(options => options.AddPolicy(Policy, policy => policy
            .AddAuthenticationSchemes(Scheme)
            .RequireAuthenticatedUser()));

        services.AddRateLimiter(options => options.AddPolicy(LoginPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(10) })));

        services.AddRazorPages(options =>
        {
            options.Conventions.AuthorizeFolder("/Admin", Policy);
            options.Conventions.AllowAnonymousToPage("/Admin/Login");
        });

        return services;
    }
}

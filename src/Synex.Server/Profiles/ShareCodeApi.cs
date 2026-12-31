using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Synex.Shared.Profiles;

namespace Synex.Server.Profiles;

/// <summary>Registration and routes of the share-code API (F5), behind a signed-in <see cref="ClaimsPrincipal"/> (F3).</summary>
public static class ShareCodeApi
{
    private const string RedeemPolicy = "share-redeem";

    public static IServiceCollection AddShareCodeApi(this IServiceCollection services)
    {
        services.AddScoped<ShareCodeService>();

        // A 6-digit code is brute-forceable, so redeem gets its own tight per-user rate
        // limit (the "lockout" PLAN.md calls for), the same pattern EmailAuth uses for
        // /verify.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RedeemPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? "anonymous",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(10) }));
        });

        return services;
    }

    public static void MapShareCodeApi(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/share").RequireAuthorization();

        group.MapPost("/", async (
            ShareCodeCreateRequest body,
            ShareCodeService shares,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            var (result, share) = await shares.GenerateAsync(GetUserId(user), body.ProfileId, body.ExpiresInDays, cancellationToken);
            return result == ShareCodeResult.ProfileNotFound ? Results.NotFound() : Results.Created($"/api/share/{share!.Id}", share);
        });

        group.MapGet("/profile/{profileId:guid}", async (
                Guid profileId,
                ShareCodeService shares,
                ClaimsPrincipal user,
                CancellationToken cancellationToken) =>
            Results.Ok(await shares.ListAsync(GetUserId(user), profileId, cancellationToken)));

        group.MapPost("/redeem", async (
                ShareCodeRedeemRequest body,
                ShareCodeService shares,
                ClaimsPrincipal user,
                CancellationToken cancellationToken) =>
            {
                var (result, profile) = await shares.RedeemAsync(GetUserId(user), body.Code, cancellationToken);

                return result switch
                {
                    ShareCodeResult.Ok => Results.Ok(profile),
                    ShareCodeResult.LimitReached => Results.Problem(
                        title: "Profile limit reached",
                        detail: $"An account can keep at most {ProfilesService.MaxProfilesPerAccount} saved profiles.",
                        statusCode: StatusCodes.Status403Forbidden),
                    _ => Results.NotFound(),
                };
            })
            .RequireRateLimiting(RedeemPolicy);

        group.MapDelete("/{id:guid}", async (Guid id, ShareCodeService shares, ClaimsPrincipal user, CancellationToken cancellationToken) =>
            await shares.RevokeAsync(GetUserId(user), id, cancellationToken) == ShareCodeResult.Ok
                ? Results.NoContent()
                : Results.NotFound());
    }

    private static Guid GetUserId(ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}

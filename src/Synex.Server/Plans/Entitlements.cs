using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;
using Synex.Shared.Plans;

namespace Synex.Server.Plans;

/// <summary>
/// The one place that decides which plan is in force. A future per-seat or
/// per-cafe license would be resolved here too.
/// </summary>
public static class Entitlements
{
    /// <summary>An expired paid plan counts as Free. Null if there is no such user.</summary>
    public static async Task<(Plan Plan, DateTimeOffset? ExpiresAtUtc)?> GetEffectivePlanAsync(
        this SynexDbContext db,
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.PlanId, u.PlanExpiresAtUtc })
            .FirstOrDefaultAsync(cancellationToken);
        if (user is null)
        {
            return null;
        }

        var active = user.PlanExpiresAtUtc is null || user.PlanExpiresAtUtc > now;
        var planId = active ? user.PlanId : Plan.FreeId;
        var plan = await db.Plans.AsNoTracking().SingleAsync(p => p.Id == planId, cancellationToken);

        return (plan, planId == Plan.FreeId ? null : user.PlanExpiresAtUtc);
    }

    public static async Task<EntitlementsResponse?> GetEntitlementsAsync(
        this SynexDbContext db,
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        if (await db.GetEffectivePlanAsync(userId, now, cancellationToken) is not var (plan, expiresAtUtc))
        {
            return null;
        }

        var profiles = await db.Profiles.CountAsync(p => p.OwnerId == userId, cancellationToken);

        return new EntitlementsResponse(
            plan.Name, plan.MaxProfiles, plan.MaxGameAccounts, plan.ShowsAds, profiles, expiresAtUtc);
    }

    public static void MapEntitlements(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/entitlements", async (
                SynexDbContext db,
                TimeProvider time,
                ClaimsPrincipal user,
                CancellationToken cancellationToken) =>
            await db.GetEntitlementsAsync(
                Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!),
                time.GetUtcNow(),
                cancellationToken) is { } entitlements
                    ? Results.Ok(entitlements)
                    : Results.Unauthorized())
            .RequireAuthorization();
}

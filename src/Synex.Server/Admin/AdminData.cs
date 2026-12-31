using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;

namespace Synex.Server.Admin;

public sealed record AdminStats(int Users, int ProUsers, int Profiles, int ActiveShareCodes, int Impressions, int Clicks);

public sealed record AdminUserRow(
    Guid Id,
    string Email,
    int PlanId,
    DateTimeOffset? PlanExpiresAtUtc,
    DateTimeOffset CreatedAtUtc,
    int Profiles);

/// <summary>The panel's queries and changes for users, plans and totals.</summary>
public sealed class AdminData(SynexDbContext db, TimeProvider time)
{
    public const int PageSize = 50;

    public async Task<AdminStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();

        return new AdminStats(
            await db.Users.CountAsync(cancellationToken),
            await db.Users.CountAsync(
                u => u.PlanId == Plan.ProId && (u.PlanExpiresAtUtc == null || u.PlanExpiresAtUtc > now),
                cancellationToken),
            await db.Profiles.CountAsync(cancellationToken),
            await db.ShareCodes.CountAsync(
                s => s.RevokedAtUtc == null && (s.ExpiresAtUtc == null || s.ExpiresAtUtc > now),
                cancellationToken),
            await db.AdEvents.CountAsync(e => e.Type == AdEventType.Impression, cancellationToken),
            await db.AdEvents.CountAsync(e => e.Type == AdEventType.Click, cancellationToken));
    }

    /// <summary>Newest first; <paramref name="page"/> starts at 1.</summary>
    public async Task<(IReadOnlyList<AdminUserRow> Rows, bool HasMore)> FindUsersAsync(
        string? search, int page, CancellationToken cancellationToken = default)
    {
        var users = db.Users.AsNoTracking();
        if (search?.Trim().ToLowerInvariant() is { Length: > 0 } text)
        {
            users = users.Where(u => u.Email.Contains(text));
        }

        var rows = await users
            .OrderByDescending(u => u.CreatedAtUtc)
            .ThenBy(u => u.Email)
            .Skip((Math.Clamp(page, 1, 100_000) - 1) * PageSize)
            .Take(PageSize + 1)
            .Select(u => new AdminUserRow(
                u.Id,
                u.Email,
                u.PlanId,
                u.PlanExpiresAtUtc,
                u.CreatedAtUtc,
                db.Profiles.Count(p => p.OwnerId == u.Id)))
            .ToListAsync(cancellationToken);

        return (rows.Take(PageSize).ToList(), rows.Count > PageSize);
    }

    /// <summary>
    /// Gives a user a plan. <paramref name="lastDay"/> is the last paid UTC
    /// day, or null for no end; Free never ends. False if the input is refused.
    /// </summary>
    public async Task<bool> SetUserPlanAsync(
        Guid userId, int planId, DateOnly? lastDay, CancellationToken cancellationToken = default)
    {
        if (planId is not (Plan.FreeId or Plan.ProId) || lastDay is { Year: > 2100 })
        {
            return false;
        }

        DateTimeOffset? expires = planId == Plan.ProId && lastDay is { } day
            ? new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
            : null;
        if (expires <= time.GetUtcNow())
        {
            return false;
        }

        return await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(
            s => s.SetProperty(u => u.PlanId, planId).SetProperty(u => u.PlanExpiresAtUtc, expires),
            cancellationToken) > 0;
    }

    public async Task<bool> SetPlanLimitsAsync(
        int planId, int maxProfiles, int maxGameAccounts, bool showsAds, CancellationToken cancellationToken = default)
    {
        if (maxProfiles is < 0 or > 10_000 || maxGameAccounts is < 1 or > 1_000)
        {
            return false;
        }

        return await db.Plans.Where(p => p.Id == planId).ExecuteUpdateAsync(
            s => s.SetProperty(p => p.MaxProfiles, maxProfiles)
                .SetProperty(p => p.MaxGameAccounts, maxGameAccounts)
                .SetProperty(p => p.ShowsAds, showsAds),
            cancellationToken) > 0;
    }
}

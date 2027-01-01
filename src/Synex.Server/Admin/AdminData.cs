using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;

namespace Synex.Server.Admin;

public sealed record AdminStats(int Users, int Profiles, int ActiveShareCodes, int Impressions, int Clicks);

public sealed record AdminUserRow(
    Guid Id,
    string Email,
    DateTimeOffset CreatedAtUtc,
    int Profiles);

/// <summary>The panel's queries and changes for users and totals.</summary>
public sealed class AdminData(SynexDbContext db, TimeProvider time)
{
    public const int PageSize = 50;

    public async Task<AdminStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();

        return new AdminStats(
            await db.Users.CountAsync(cancellationToken),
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
                u.CreatedAtUtc,
                db.Profiles.Count(p => p.OwnerId == u.Id)))
            .ToListAsync(cancellationToken);

        return (rows.Take(PageSize).ToList(), rows.Count > PageSize);
    }
}

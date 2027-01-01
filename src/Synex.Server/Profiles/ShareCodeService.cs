using System.Globalization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;
using Synex.Shared.Profiles;

namespace Synex.Server.Profiles;

public enum ShareCodeResult
{
    Ok,

    /// <summary>Generate only: no such profile owned by the caller.</summary>
    ProfileNotFound,

    /// <summary>Revoke only: no such active share code owned (via its profile) by the caller.</summary>
    NotFound,

    /// <summary>Redeem only: the code does not exist, is revoked, or has expired.</summary>
    CodeNotFound,

    /// <summary>Redeem only: the redeemer already has as many profiles as an account may keep.</summary>
    LimitReached,
}

/// <summary>
/// Generates, redeems and revokes the 6-digit codes that let one user hand a
/// saved profile to another (F5). Redeeming imports a copy through
/// <see cref="ProfilesService"/>, so F4's size/validation/account-limit rules
/// apply the same way they do to a direct upload — the shared content was
/// already checked (and sanitized) when its owner first saved it.
/// </summary>
public sealed class ShareCodeService(SynexDbContext db, ProfilesService profiles, TimeProvider time)
{
    public const int DefaultLifetimeDays = 30;
    public const int MaxLifetimeDays = 90;
    private const int CodeDigits = 6;
    private const int MaxGenerateAttempts = 10;

    public async Task<(ShareCodeResult Result, ShareCodeSummary? Share)> GenerateAsync(
        Guid ownerId, Guid profileId, int? expiresInDays, CancellationToken cancellationToken = default)
    {
        var owns = await db.Profiles.AnyAsync(p => p.Id == profileId && p.OwnerId == ownerId, cancellationToken);
        if (!owns)
        {
            return (ShareCodeResult.ProfileNotFound, null);
        }

        var now = time.GetUtcNow();
        var lifetimeDays = Math.Clamp(expiresInDays ?? DefaultLifetimeDays, 1, MaxLifetimeDays);
        var expiresAt = now.AddDays(lifetimeDays);

        for (var attempt = 0; attempt < MaxGenerateAttempts; attempt++)
        {
            var share = new ShareCode
            {
                Id = Guid.NewGuid(),
                Code = GenerateCode(),
                ProfileId = profileId,
                CreatedAtUtc = now,
                ExpiresAtUtc = expiresAt,
            };

            db.ShareCodes.Add(share);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return (ShareCodeResult.Ok, ToSummary(share));
            }
            catch (DbUpdateException) when (attempt < MaxGenerateAttempts - 1)
            {
                // Another live code already has this 6-digit value (the unique partial
                // index in SynexDbContext); detach the failed insert and try a fresh one.
                db.Entry(share).State = EntityState.Detached;
            }
        }

        throw new InvalidOperationException("Could not find a free share code after several attempts.");
    }

    public async Task<(ShareCodeResult Result, ProfileSummary? Profile)> RedeemAsync(
        Guid redeemerId, string? code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return (ShareCodeResult.CodeNotFound, null);
        }

        var now = time.GetUtcNow();
        var share = await db.ShareCodes
            .Include(s => s.Profile)
            .FirstOrDefaultAsync(
                s => s.Code == code && s.RevokedAtUtc == null && (s.ExpiresAtUtc == null || s.ExpiresAtUtc > now),
                cancellationToken);

        if (share?.Profile is null)
        {
            return (ShareCodeResult.CodeNotFound, null);
        }

        var (result, created) = await profiles.CreateAsync(
            redeemerId, share.Profile.GameId, share.Profile.Name, share.Profile.Content, cancellationToken);

        if (result == ProfileWriteResult.LimitReached)
        {
            return (ShareCodeResult.LimitReached, null);
        }

        share.RedeemCount++;
        await db.SaveChangesAsync(cancellationToken);

        return (ShareCodeResult.Ok, created);
    }

    public async Task<ShareCodeResult> RevokeAsync(Guid ownerId, Guid shareId, CancellationToken cancellationToken = default)
    {
        var share = await db.ShareCodes
            .Include(s => s.Profile)
            .FirstOrDefaultAsync(s => s.Id == shareId && s.RevokedAtUtc == null, cancellationToken);

        if (share?.Profile is null || share.Profile.OwnerId != ownerId)
        {
            return ShareCodeResult.NotFound;
        }

        share.RevokedAtUtc = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);

        return ShareCodeResult.Ok;
    }

    /// <summary>A profile's currently-active (not revoked, not expired) share codes; owner only.</summary>
    public async Task<IReadOnlyList<ShareCodeSummary>> ListAsync(
        Guid ownerId, Guid profileId, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();

        return await db.ShareCodes.AsNoTracking()
            .Where(s => s.ProfileId == profileId
                && s.Profile!.OwnerId == ownerId
                && s.RevokedAtUtc == null
                && (s.ExpiresAtUtc == null || s.ExpiresAtUtc > now))
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => new ShareCodeSummary(s.Id, s.Code, s.ProfileId, s.CreatedAtUtc, s.ExpiresAtUtc, s.RedeemCount))
            .ToListAsync(cancellationToken);
    }

    private static string GenerateCode() =>
        RandomNumberGenerator.GetInt32(0, (int)Math.Pow(10, CodeDigits))
            .ToString($"D{CodeDigits}", CultureInfo.InvariantCulture);

    private static ShareCodeSummary ToSummary(ShareCode share) =>
        new(share.Id, share.Code, share.ProfileId, share.CreatedAtUtc, share.ExpiresAtUtc, share.RedeemCount);
}

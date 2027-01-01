using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Synex.Core.Profiles;
using Synex.Server.Data;
using Synex.Shared.Profiles;

namespace Synex.Server.Profiles;

public enum ProfileValidationError
{
    None,
    InvalidGameId,
    InvalidName,
    EmptyContent,
    ContentTooLarge,
    InvalidContent,

    /// <summary>The content still contains a raw identifier shape the client was supposed to redact (B9's <see cref="ProfileSanitizer"/>).</summary>
    NotSanitized,
}

public enum ProfileWriteResult
{
    Ok,

    /// <summary>Create only: the owner already has as many profiles as an account may keep.</summary>
    LimitReached,

    /// <summary>Update/delete only: no such profile, or it belongs to someone else.</summary>
    NotFound,
}

/// <summary>
/// CRUD for a signed-in user's saved profiles (F4). Field checks and the
/// per-account count limit live here, independent of HTTP, so they can be
/// unit-tested directly; <see cref="ProfilesApi"/> only translates this to
/// routes and status codes, the same split <see cref="Auth.OtpService"/>
/// and <see cref="Auth.EmailAuth"/> use.
/// </summary>
public sealed class ProfilesService(SynexDbContext db, TimeProvider time)
{
    /// <summary>
    /// Well under Program.cs's whole-request limit, so one huge profile
    /// can't eat the body budget meant for everyone else's requests.
    /// </summary>
    public const int MaxContentBytes = 256 * 1024;

    /// <summary>A generous anti-abuse cap on saved profiles per account; not tied to any plan.</summary>
    public const int MaxProfilesPerAccount = 100;

    /// <summary>
    /// Field checks, a size cap, that it parses as a profile file (B9's
    /// <see cref="ProfileStorage"/>), and that every document is already
    /// sanitized (B9's <see cref="ProfileSanitizer"/>) — the server
    /// refuses an unredacted upload rather than silently cleaning it, so a
    /// client bug is never mistaken for a sanitized save.
    /// </summary>
    public static ProfileValidationError Validate(string? gameId, string? name, string? content)
    {
        if (string.IsNullOrWhiteSpace(gameId) || gameId.Length > 32)
        {
            return ProfileValidationError.InvalidGameId;
        }

        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
        {
            return ProfileValidationError.InvalidName;
        }

        if (string.IsNullOrEmpty(content))
        {
            return ProfileValidationError.EmptyContent;
        }

        if (Encoding.UTF8.GetByteCount(content) > MaxContentBytes)
        {
            return ProfileValidationError.ContentTooLarge;
        }

        GameProfile parsed;
        try
        {
            parsed = ProfileStorage.Deserialize(content);
        }
        catch (JsonException)
        {
            return ProfileValidationError.InvalidContent;
        }

        return parsed.Documents.Any(document => ProfileSanitizer.Sanitize(document.RawText) != document.RawText)
            ? ProfileValidationError.NotSanitized
            : ProfileValidationError.None;
    }

    public async Task<IReadOnlyList<ProfileSummary>> ListAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await db.Profiles.AsNoTracking()
            .Where(p => p.OwnerId == userId)
            .OrderByDescending(p => p.UpdatedAtUtc)
            .Select(p => new ProfileSummary(p.Id, p.GameId, p.Name, p.CreatedAtUtc, p.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<ProfileDetail?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var profile = await db.Profiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId, cancellationToken);

        return profile is null
            ? null
            : new ProfileDetail(profile.Id, profile.GameId, profile.Name, profile.Content, profile.CreatedAtUtc, profile.UpdatedAtUtc);
    }

    /// <summary>Caller must have run <see cref="Validate"/> first; this only enforces the per-account count limit.</summary>
    public async Task<(ProfileWriteResult Result, ProfileSummary? Profile)> CreateAsync(
        Guid userId, string gameId, string name, string content, CancellationToken cancellationToken = default)
    {
        // Writing the user row first locks it until commit, so parallel
        // uploads of one user cannot all pass the count check.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Users.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Email, u => u.Email), cancellationToken);

        var count = await db.Profiles.CountAsync(p => p.OwnerId == userId, cancellationToken);

        if (count >= MaxProfilesPerAccount)
        {
            return (ProfileWriteResult.LimitReached, null);
        }

        var now = time.GetUtcNow();
        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            OwnerId = userId,
            GameId = gameId,
            Name = name,
            Content = content,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        db.Profiles.Add(profile);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return (ProfileWriteResult.Ok, new ProfileSummary(profile.Id, profile.GameId, profile.Name, profile.CreatedAtUtc, profile.UpdatedAtUtc));
    }

    /// <summary>Caller must have run <see cref="Validate"/> first.</summary>
    public async Task<(ProfileWriteResult Result, ProfileSummary? Profile)> UpdateAsync(
        Guid userId, Guid id, string gameId, string name, string content, CancellationToken cancellationToken = default)
    {
        var profile = await db.Profiles.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId, cancellationToken);
        if (profile is null)
        {
            return (ProfileWriteResult.NotFound, null);
        }

        profile.GameId = gameId;
        profile.Name = name;
        profile.Content = content;
        profile.UpdatedAtUtc = time.GetUtcNow();

        await db.SaveChangesAsync(cancellationToken);

        return (ProfileWriteResult.Ok, new ProfileSummary(profile.Id, profile.GameId, profile.Name, profile.CreatedAtUtc, profile.UpdatedAtUtc));
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await db.Profiles.Where(p => p.Id == id && p.OwnerId == userId).ExecuteDeleteAsync(cancellationToken) > 0;
}

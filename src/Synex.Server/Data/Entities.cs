namespace Synex.Server.Data;

// All timestamps are UTC (offset zero); PostgreSQL rejects other offsets.

/// <summary>A subscription tier and its limits.</summary>
public sealed class Plan
{
    public const int FreeId = 1;
    public const int ProId = 2;

    public int Id { get; set; }

    public required string Name { get; set; }

    public int MaxProfiles { get; set; }

    public int MaxGameAccounts { get; set; }

    public bool ShowsAds { get; set; }
}

/// <summary>A signed-up person. No passwords: Google or an emailed code.</summary>
public sealed class User
{
    public Guid Id { get; set; }

    /// <summary>Stored lowercase.</summary>
    public required string Email { get; set; }

    /// <summary>The Google account's stable "sub" claim, if linked.</summary>
    public string? GoogleSubject { get; set; }

    public int PlanId { get; set; } = Plan.FreeId;

    public Plan? Plan { get; set; }

    /// <summary>When the paid plan ends; null for Free or a plan without an end.</summary>
    public DateTimeOffset? PlanExpiresAtUtc { get; set; }

    public bool IsAdmin { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }
}

/// <summary>A pending one-time sign-in code. Only its hash is kept.</summary>
public sealed class EmailOtp
{
    public Guid Id { get; set; }

    public required string Email { get; set; }

    public required string CodeHash { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public int FailedAttempts { get; set; }

    public DateTimeOffset? ConsumedAtUtc { get; set; }
}

/// <summary>A refresh token. Only its hash is kept.</summary>
public sealed class RefreshToken
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public User? User { get; set; }

    public required string TokenHash { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }
}

/// <summary>A user's synced settings profile.</summary>
public sealed class Profile
{
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }

    public User? Owner { get; set; }

    public required string GameId { get; set; }

    public required string Name { get; set; }

    /// <summary>The profile file as JSON, with personal identifiers already removed.</summary>
    public required string Content { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }
}

/// <summary>A numeric code that lets another user import a profile.</summary>
public sealed class ShareCode
{
    public Guid Id { get; set; }

    public required string Code { get; set; }

    public Guid ProfileId { get; set; }

    public Profile? Profile { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    /// <summary>Set on revocation; also frees the code for reuse.</summary>
    public DateTimeOffset? RevokedAtUtc { get; set; }

    public int RedeemCount { get; set; }
}

/// <summary>An ad shown inside Synex's own window.</summary>
public sealed class Ad
{
    public Guid Id { get; set; }

    public required string Title { get; set; }

    public required string ImageUrl { get; set; }

    public required string TargetUrl { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset? StartsAtUtc { get; set; }

    public DateTimeOffset? EndsAtUtc { get; set; }
}

public enum AdEventType
{
    Impression = 1,
    Click = 2,
}

/// <summary>One impression or click. Deliberately not linked to a user.</summary>
public sealed class AdEvent
{
    public long Id { get; set; }

    public Guid AdId { get; set; }

    public Ad? Ad { get; set; }

    public AdEventType Type { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; }
}

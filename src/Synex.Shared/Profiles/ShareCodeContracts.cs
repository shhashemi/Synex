namespace Synex.Shared.Profiles;

/// <summary>Body of <c>POST /api/share</c>.</summary>
public sealed record ShareCodeCreateRequest(Guid ProfileId, int? ExpiresInDays);

/// <summary>Body of <c>POST /api/share/redeem</c>.</summary>
public sealed record ShareCodeRedeemRequest(string? Code);

/// <summary>A share code the caller created, or one of theirs still listed as active.</summary>
public sealed record ShareCodeSummary(Guid Id, string Code, Guid ProfileId, DateTimeOffset CreatedAtUtc, DateTimeOffset? ExpiresAtUtc, int RedeemCount);

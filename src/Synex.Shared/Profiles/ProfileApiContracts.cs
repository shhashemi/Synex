namespace Synex.Shared.Profiles;

/// <summary>
/// Body of <c>POST /api/profiles</c> and <c>PUT /api/profiles/{id}</c>: a
/// client-built, already-sanitized profile file (see
/// <c>Synex.Core.Profiles.ProfileStorage</c>) as <see cref="Content"/>.
/// </summary>
public sealed record ProfileUploadRequest(string? GameId, string? Name, string? Content);

/// <summary>One row of <c>GET /api/profiles</c>. No <c>Content</c>, to keep the list cheap.</summary>
public sealed record ProfileSummary(Guid Id, string GameId, string Name, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

/// <summary>Body of <c>GET /api/profiles/{id}</c>: a summary plus the full profile file.</summary>
public sealed record ProfileDetail(Guid Id, string GameId, string Name, string Content, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

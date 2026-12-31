namespace Synex.Shared.Plans;

/// <summary>
/// Body of <c>GET /api/entitlements</c>: what the signed-in user may do now.
/// <see cref="MaxGameAccounts"/> is enforced by the client, because account
/// ids never leave the user's computer.
/// </summary>
/// <param name="ExpiresAtUtc">When a paid plan ends; null if it does not.</param>
public sealed record EntitlementsResponse(
    string Plan,
    int MaxProfiles,
    int MaxGameAccounts,
    bool ShowsAds,
    int ProfileCount,
    DateTimeOffset? ExpiresAtUtc);

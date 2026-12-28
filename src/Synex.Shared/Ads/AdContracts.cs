namespace Synex.Shared.Ads;

/// <summary>
/// One ad of <c>GET /api/ads</c>. The client shows it inside its own window
/// only, may cache it for offline use, and opens <see cref="TargetUrl"/> in
/// the browser.
/// </summary>
public sealed record AdResponse(Guid Id, string Title, string ImageUrl, string TargetUrl);

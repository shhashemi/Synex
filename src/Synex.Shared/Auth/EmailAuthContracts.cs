namespace Synex.Shared.Auth;

/// <summary>Body of <c>POST /api/auth/email/request</c>.</summary>
public sealed record EmailCodeRequest(string? Email);

/// <summary>Body of <c>POST /api/auth/email/verify</c>.</summary>
public sealed record EmailCodeVerification(string? Email, string? Code);

/// <summary>Result of a successful sign-in: the user and a fresh token pair.</summary>
public sealed record SignInResponse(Guid UserId, string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, string RefreshToken);

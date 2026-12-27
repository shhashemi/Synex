namespace Synex.Shared.Auth;

/// <summary>Body of <c>POST /api/auth/google</c>: an ID token the client got from Google Sign-In.</summary>
public sealed record GoogleSignInRequest(string? IdToken);

/// <summary>Body of <c>POST /api/auth/refresh</c>.</summary>
public sealed record RefreshRequest(string? RefreshToken);

/// <summary>A fresh access/refresh token pair, returned by sign-in and by refresh.</summary>
public sealed record TokenResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, string RefreshToken);

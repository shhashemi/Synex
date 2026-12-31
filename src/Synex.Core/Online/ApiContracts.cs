namespace Synex.Core.Online;

/// <summary>The signed-in user's token pair. Secret: never log or upload.</summary>
public sealed record AuthTokens(string AccessToken, string RefreshToken);

/// <summary>Keeps <see cref="AuthTokens"/> between runs; the client encrypts them.</summary>
public interface ITokenStore
{
    /// <summary>Returns null when signed out or the stored data cannot be read.</summary>
    Task<AuthTokens?> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(AuthTokens tokens, CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
}

/// <summary>Why a call failed, so the UI can pick a Persian message.</summary>
public enum ApiError
{
    None,
    Offline,
    Unauthorized,
    InvalidRequest,
    NotFound,
    TooManyRequests,
    Unavailable,
    ServerError,

    /// <summary>This client is older than the server's minimum version.</summary>
    UpdateRequired,
}

public sealed record ApiResult(ApiError Error)
{
    public bool IsSuccess => Error == ApiError.None;
}

/// <summary><see cref="Value"/> is set exactly when <see cref="Error"/> is None.</summary>
public sealed record ApiResult<T>(ApiError Error, T? Value = default)
{
    public bool IsSuccess => Error == ApiError.None;
}

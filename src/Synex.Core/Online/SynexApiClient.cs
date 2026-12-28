using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Synex.Shared.Auth;

namespace Synex.Core.Online;

/// <summary>
/// Typed access to the Synex server: sign-in, and authorized calls that renew
/// an expired access token once. Failures come back as <see cref="ApiError"/>;
/// only cancellation by the caller throws.
/// </summary>
public sealed class SynexApiClient(HttpClient http, ITokenStore tokenStore) : IDisposable
{
    // Refresh tokens rotate on use, so only one caller may change the session at a time.
    private readonly SemaphoreSlim _session = new(1, 1);

    /// <summary>Raised after a successful sign-in and after sign-out.</summary>
    public event EventHandler? SessionChanged;

    public void Dispose() => _session.Dispose();

    public async Task<bool> IsSignedInAsync(CancellationToken cancellationToken = default) =>
        await tokenStore.LoadAsync(cancellationToken) is not null;

    public async Task<ApiResult> RequestEmailCodeAsync(string email, CancellationToken cancellationToken = default)
    {
        var (error, response) = await TrySendAsync(
            HttpMethod.Post, "api/auth/email/request", new EmailCodeRequest(email), null, cancellationToken);
        response?.Dispose();
        return new ApiResult(error);
    }

    public Task<ApiResult<SignInResponse>> VerifyEmailCodeAsync(
        string email, string code, CancellationToken cancellationToken = default) =>
        SignInAsync("api/auth/email/verify", new EmailCodeVerification(email, code), cancellationToken);

    public Task<ApiResult<SignInResponse>> SignInWithGoogleAsync(
        string idToken, CancellationToken cancellationToken = default) =>
        SignInAsync("api/auth/google", new GoogleSignInRequest(idToken), cancellationToken);

    /// <summary>Forgets the session on this computer.</summary>
    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        await _session.WaitAsync(cancellationToken);
        try
        {
            await tokenStore.ClearAsync(cancellationToken);
        }
        finally
        {
            _session.Release();
        }

        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A GET that needs no account and sends no token.</summary>
    public async Task<ApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        var (error, response) = await TrySendAsync(HttpMethod.Get, path, null, null, cancellationToken);
        using (response)
        {
            return response is null
                ? new ApiResult<T>(error)
                : await ReadAsync<T>(response, cancellationToken);
        }
    }

    /// <summary>A POST with no body that needs no account and sends no token.</summary>
    public async Task<ApiResult> PostPublicAsync(string path, CancellationToken cancellationToken = default)
    {
        var (error, response) = await TrySendAsync(HttpMethod.Post, path, null, null, cancellationToken);
        response?.Dispose();
        return new ApiResult(error);
    }

    public Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default) =>
        SendAuthorizedAsync<T>(HttpMethod.Get, path, null, cancellationToken);

    public Task<ApiResult<T>> PostAsync<T>(string path, object? body, CancellationToken cancellationToken = default) =>
        SendAuthorizedAsync<T>(HttpMethod.Post, path, body, cancellationToken);

    public Task<ApiResult<T>> PutAsync<T>(string path, object body, CancellationToken cancellationToken = default) =>
        SendAuthorizedAsync<T>(HttpMethod.Put, path, body, cancellationToken);

    public async Task<ApiResult> DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        var (error, response) = await SendWithTokenAsync(HttpMethod.Delete, path, null, cancellationToken);
        response?.Dispose();
        return new ApiResult(error);
    }

    private async Task<ApiResult<SignInResponse>> SignInAsync(
        string path, object body, CancellationToken cancellationToken)
    {
        await _session.WaitAsync(cancellationToken);
        try
        {
            var (error, response) = await TrySendAsync(HttpMethod.Post, path, body, null, cancellationToken);
            using (response)
            {
                if (response is null)
                {
                    return new ApiResult<SignInResponse>(error);
                }

                var result = await ReadAsync<SignInResponse>(response, cancellationToken);
                if (result.Value is { AccessToken: not null, RefreshToken: not null } signedIn)
                {
                    await tokenStore.SaveAsync(
                        new AuthTokens(signedIn.AccessToken, signedIn.RefreshToken), cancellationToken);
                    SessionChanged?.Invoke(this, EventArgs.Empty);
                    return result;
                }

                return new ApiResult<SignInResponse>(result.IsSuccess ? ApiError.ServerError : result.Error);
            }
        }
        finally
        {
            _session.Release();
        }
    }

    private async Task<ApiResult<T>> SendAuthorizedAsync<T>(
        HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        var (error, response) = await SendWithTokenAsync(method, path, body, cancellationToken);
        using (response)
        {
            return response is null
                ? new ApiResult<T>(error)
                : await ReadAsync<T>(response, cancellationToken);
        }
    }

    private async Task<(ApiError, HttpResponseMessage?)> SendWithTokenAsync(
        HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        if (await tokenStore.LoadAsync(cancellationToken) is not { } tokens)
        {
            return (ApiError.Unauthorized, null);
        }

        var first = await TrySendAsync(method, path, body, tokens.AccessToken, cancellationToken);
        if (first.Error != ApiError.Unauthorized)
        {
            return first;
        }

        var (refreshError, renewed) = await RefreshAsync(tokens, cancellationToken);
        return renewed is null
            ? (refreshError, null)
            : await TrySendAsync(method, path, body, renewed.AccessToken, cancellationToken);
    }

    private async Task<(ApiError, AuthTokens?)> RefreshAsync(AuthTokens used, CancellationToken cancellationToken)
    {
        await _session.WaitAsync(cancellationToken);
        try
        {
            var current = await tokenStore.LoadAsync(cancellationToken);
            if (current is null)
            {
                return (ApiError.Unauthorized, null);
            }

            // Another call renewed the session while this one was waiting.
            if (current.RefreshToken != used.RefreshToken)
            {
                return (ApiError.None, current);
            }

            // Not cancellable: once the server rotates the token, the reply must be saved.
            var (error, response) = await TrySendAsync(
                HttpMethod.Post, "api/auth/refresh", new RefreshRequest(current.RefreshToken), null, CancellationToken.None);
            using (response)
            {
                var result = response is null
                    ? new ApiResult<TokenResponse>(error)
                    : await ReadAsync<TokenResponse>(response, CancellationToken.None);
                if (result.Value is { AccessToken: not null, RefreshToken: not null } pair)
                {
                    var renewed = new AuthTokens(pair.AccessToken, pair.RefreshToken);
                    await tokenStore.SaveAsync(renewed, CancellationToken.None);
                    return (ApiError.None, renewed);
                }

                // Only a definite rejection ends the session; outages keep it.
                if (result.Error == ApiError.Unauthorized)
                {
                    await tokenStore.ClearAsync(CancellationToken.None);
                }

                return (result.IsSuccess ? ApiError.ServerError : result.Error, null);
            }
        }
        finally
        {
            _session.Release();
        }
    }

    /// <summary>A response is returned only for success status codes.</summary>
    private async Task<(ApiError Error, HttpResponseMessage? Response)> TrySendAsync(
        HttpMethod method, string path, object? body, string? accessToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (ApiError.Offline, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (ApiError.Offline, null); // HttpClient timeout.
        }

        if (response.IsSuccessStatusCode)
        {
            return (ApiError.None, response);
        }

        using (response)
        {
            var error = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => ApiError.Unauthorized,
                HttpStatusCode.NotFound => ApiError.NotFound,
                HttpStatusCode.TooManyRequests => ApiError.TooManyRequests,
                HttpStatusCode.ServiceUnavailable => ApiError.Unavailable,
                HttpStatusCode.UpgradeRequired => ApiError.UpdateRequired,
                >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError => ApiError.InvalidRequest,
                _ => ApiError.ServerError,
            };
            return (error, null);
        }
    }

    private static async Task<ApiResult<T>> ReadAsync<T>(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
            return value is null
                ? new ApiResult<T>(ApiError.ServerError)
                : new ApiResult<T>(ApiError.None, value);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // For example a captive portal answering with an HTML page.
            return new ApiResult<T>(ApiError.ServerError);
        }
    }
}

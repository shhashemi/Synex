using System.Net;
using System.Net.Http.Json;
using Synex.Core.Online;
using Synex.Shared.Auth;
using Xunit;

namespace Synex.Tests.Online;

public sealed class SynexApiClientTests
{
    private sealed class MemoryTokenStore : ITokenStore
    {
        public AuthTokens? Tokens { get; set; } = new("old-access", "old-refresh");

        public Task<AuthTokens?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Tokens);

        public Task SaveAsync(AuthTokens tokens, CancellationToken cancellationToken = default)
        {
            Tokens = tokens;
            return Task.CompletedTask;
        }

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            Tokens = null;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int RefreshCount;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath == "/api/auth/refresh")
            {
                Interlocked.Increment(ref RefreshCount);
            }

            await Task.Yield();
            return respond(request);
        }
    }

    private sealed record Item(string Name);

    private static HttpResponseMessage Status(HttpStatusCode code) => new(code);

    private static HttpResponseMessage Json<T>(T value) =>
        new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };

    // The data route accepts only the new access token.
    private static HttpResponseMessage Server(HttpRequestMessage request, HttpStatusCode refreshStatus)
    {
        if (request.RequestUri!.AbsolutePath == "/api/auth/refresh")
        {
            return refreshStatus == HttpStatusCode.OK
                ? Json(new TokenResponse("new-access", DateTimeOffset.UnixEpoch, "new-refresh"))
                : Status(refreshStatus);
        }

        return request.Headers.Authorization?.Parameter == "new-access"
            ? Json(new Item("ok"))
            : Status(HttpStatusCode.Unauthorized);
    }

    private static SynexApiClient Create(FakeHandler handler, ITokenStore store) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://server.test/") }, store);

    [Fact]
    public async Task ExpiredAccessToken_IsRefreshedOnceForParallelCalls()
    {
        var store = new MemoryTokenStore();
        var handler = new FakeHandler(r => Server(r, HttpStatusCode.OK));
        using var client = Create(handler, store);

        var results = await Task.WhenAll(client.GetAsync<Item>("api/items"), client.GetAsync<Item>("api/items"));

        Assert.All(results, r => Assert.Equal("ok", r.Value?.Name));
        Assert.Equal(1, handler.RefreshCount);
        Assert.Equal(new AuthTokens("new-access", "new-refresh"), store.Tokens);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, ApiError.Unauthorized, false)]
    [InlineData(HttpStatusCode.InternalServerError, ApiError.ServerError, true)]
    public async Task FailedRefresh_SignsOutOnlyWhenRejected(HttpStatusCode status, ApiError error, bool kept)
    {
        var store = new MemoryTokenStore();
        using var client = Create(new FakeHandler(r => Server(r, status)), store);

        var result = await client.GetAsync<Item>("api/items");

        Assert.Equal(error, result.Error);
        Assert.Equal(kept, store.Tokens is not null);
    }

    [Fact]
    public async Task NetworkFailure_IsOffline()
    {
        using var client = Create(new FakeHandler(_ => throw new HttpRequestException()), new MemoryTokenStore());

        var result = await client.GetAsync<Item>("api/items");

        Assert.Equal(ApiError.Offline, result.Error);
    }

    [Fact]
    public async Task EmailSignIn_StoresTokens()
    {
        var store = new MemoryTokenStore { Tokens = null };
        var response = new SignInResponse(Guid.NewGuid(), "a", DateTimeOffset.UnixEpoch, "r");
        using var client = Create(new FakeHandler(_ => Json(response)), store);

        var result = await client.VerifyEmailCodeAsync("user@example.com", "123456");

        Assert.True(result.IsSuccess);
        Assert.Equal(new AuthTokens("a", "r"), store.Tokens);
    }

    [Theory]
    [InlineData("https://my.server/app", "https://my.server/app/")]
    [InlineData("http://localhost:5000", "http://localhost:5000/")]
    [InlineData("http://my.server", ServerAddress.Default)]
    [InlineData(null, ServerAddress.Default)]
    public void ServerAddress_RequiresHttpsOrLoopback(string? configured, string expected)
    {
        Assert.Equal(expected, ServerAddress.Resolve(configured).AbsoluteUri);
    }
}

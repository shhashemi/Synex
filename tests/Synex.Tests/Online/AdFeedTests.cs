using System.Net;
using System.Net.Http.Json;
using Synex.Core.Online;
using Synex.Shared.Ads;
using Synex.Shared.Plans;
using Xunit;

namespace Synex.Tests.Online;

public sealed class AdFeedTests : IDisposable
{
    private readonly string _cache = Path.Combine(Path.GetTempPath(), "synex-ad-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeServer _server = new();
    private readonly Tokens _tokens = new();

    public void Dispose()
    {
        if (Directory.Exists(_cache))
        {
            Directory.Delete(_cache, recursive: true);
        }
    }

    private AdFeed Feed()
    {
        var http = new HttpClient(_server) { BaseAddress = new Uri("https://server.test/") };
        return new AdFeed(new SynexApiClient(http, _tokens), new HttpClient(_server), _cache, TimeProvider.System);
    }

    [Fact]
    public async Task SignedOut_GetsOnlyHttpsAds()
    {
        var ads = await Feed().LoadAsync();

        Assert.Equal("Good", Assert.Single(ads).Title);
    }

    [Fact]
    public async Task PlanWithoutAds_HidesThem_AlsoOffline()
    {
        _tokens.Current = new AuthTokens("access", "refresh");
        _server.ShowsAds = false;

        Assert.Empty(await Feed().LoadAsync());

        _server.Offline = true;
        Assert.Empty(await Feed().LoadAsync());
    }

    [Fact]
    public async Task Offline_ShowsTheCachedAds()
    {
        await Feed().LoadAsync();
        _server.Offline = true;

        Assert.Single(await Feed().LoadAsync());
    }

    [Fact]
    public async Task OversizedImage_IsNotUsed()
    {
        _server.ImageSize = AdFeed.MaxImageBytes + 1;
        var ad = Assert.Single(await Feed().LoadAsync());

        Assert.Null(await Feed().GetImageAsync(ad));
    }

    private sealed class Tokens : ITokenStore
    {
        public AuthTokens? Current { get; set; }

        public Task<AuthTokens?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Current);

        public Task SaveAsync(AuthTokens tokens, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ClearAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public bool Offline { get; set; }

        public bool ShowsAds { get; set; } = true;

        public int ImageSize { get; set; } = 10;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Offline)
            {
                throw new HttpRequestException("offline");
            }

            HttpContent content = request.RequestUri!.AbsolutePath switch
            {
                "/api/entitlements" => JsonContent.Create(new EntitlementsResponse("Pro", 100, 10, ShowsAds, 0, null)),
                "/api/ads" => JsonContent.Create(new[]
                {
                    new AdResponse(Guid.NewGuid(), "Good", "https://img.test/a.png", "https://shop.test/"),
                    new AdResponse(Guid.NewGuid(), "Bad", "https://img.test/b.png", "file:///c:/x.exe"),
                }),
                _ => new ByteArrayContent(new byte[ImageSize]),
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}

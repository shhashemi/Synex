using System.Net;
using System.Net.Http.Json;
using Synex.Core.Online;
using Synex.Shared.Updates;
using Xunit;

namespace Synex.Tests.Online;

public sealed class MinimumVersionHandlerTests
{
    private static readonly Uri Policy = new("https://server.test/api/updates/version");

    private static async Task<HttpStatusCode> CallAsync(string current, FakeServer server)
    {
        var handler = new MinimumVersionHandler(Policy, Version.Parse(current), TimeProvider.System)
        {
            InnerHandler = server,
        };
        using var http = new HttpClient(handler);
        using var response = await http.GetAsync(new Uri("https://server.test/api/ads"));
        return response.StatusCode;
    }

    [Theory]
    [InlineData("1.1.9", HttpStatusCode.UpgradeRequired)]
    [InlineData("1.2.0", HttpStatusCode.OK)]
    [InlineData("2.0.0", HttpStatusCode.OK)]
    public async Task OnlyAnOlderClientIsBlocked(string current, HttpStatusCode expected) =>
        Assert.Equal(expected, await CallAsync(current, new FakeServer()));

    [Fact]
    public async Task UnreadablePolicy_BlocksNothing() =>
        Assert.Equal(HttpStatusCode.OK, await CallAsync("0.0.1", new FakeServer { PolicyFails = true }));

    private sealed class FakeServer : HttpMessageHandler
    {
        public bool PolicyFails { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri != Policy)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            }

            return Task.FromResult(PolicyFails
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new ClientVersionPolicy("1.2.0")),
                });
        }
    }
}

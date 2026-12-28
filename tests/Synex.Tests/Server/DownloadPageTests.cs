using Microsoft.Extensions.Configuration;
using Synex.Server.Pages;
using Xunit;

namespace Synex.Tests.Server;

public sealed class DownloadPageTests
{
    [Theory]
    [InlineData("https://example.com/setup.exe", "https://example.com/setup.exe")]
    [InlineData("http://example.com/setup.exe", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData(null, null)]
    public void OnGet_OffersOnlyHttpsDownloads(string? configured, string? expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Site:DownloadUrl", configured)])
            .Build();
        var page = new DownloadModel(configuration);

        page.OnGet();

        Assert.Equal(expected, page.DownloadUrl);
    }
}

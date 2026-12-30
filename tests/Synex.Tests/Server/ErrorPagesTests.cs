using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Synex.Server.Errors;
using Xunit;

namespace Synex.Tests.Server;

public sealed class ErrorPagesTests
{
    [Theory]
    [InlineData("/missing", "text/html", HttpStatusCode.NotFound, "error 404")]
    [InlineData("/boom", "text/html", HttpStatusCode.InternalServerError, "error 500")]
    [InlineData("/missing", "application/json", HttpStatusCode.NotFound, "")]
    [InlineData("/api/item", "application/json", HttpStatusCode.NotFound, "")]
    [InlineData("/boom", "application/json", HttpStatusCode.InternalServerError, "")]
    public async Task OnlyBrowsersGetAnErrorPage(string path, string accept, HttpStatusCode status, string body)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.UseErrorPages();
        app.MapGet("/error/{code:int}", (int code) => $"error {code}");
        app.MapGet("/api/item", () => Results.NotFound());
        app.MapGet("/boom", string () => throw new InvalidOperationException("boom"));
        await app.StartAsync();

        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Accept", accept);
        using var response = await client.SendAsync(request);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(body, await response.Content.ReadAsStringAsync());
    }
}

using System.Net;
using Synex.Core.Online;
using Xunit;

namespace Synex.Tests.Online;

public sealed class GoogleSignInFlowTests
{
    private sealed class TokenHandler : HttpMessageHandler
    {
        public string Form { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Form = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"id_token\":\"jwt\"}") };
        }
    }

    private static Dictionary<string, string> Query(Uri uri) => uri.Query.TrimStart('?')
        .Split('&')
        .Select(p => p.Split('=', 2))
        .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]));

    // Plays the browser: an unrelated request first, then Google's redirect.
    private static async Task RedirectAsync(Uri authorization, string answer)
    {
        var query = Query(authorization);
        using var browser = new HttpClient();
        using var stray = await browser.GetAsync(new Uri(query["redirect_uri"] + "?state=wrong&code=x"));
        using var real = await browser.GetAsync(
            new Uri($"{query["redirect_uri"]}?state={query["state"]}&{answer}"));
    }

    [Fact]
    public async Task Redirect_WithCode_ReturnsIdToken()
    {
        var handler = new TokenHandler();
        var flow = new GoogleSignInFlow(new HttpClient(handler), "id", "secret");
        var browsing = Task.CompletedTask;

        var result = await flow.RunAsync(uri => browsing = Task.Run(() => RedirectAsync(uri, "code=abc")));
        await browsing;

        Assert.Equal(new GoogleSignInResult(GoogleSignInError.None, "jwt"), result);
        Assert.Contains("code=abc", handler.Form, StringComparison.Ordinal);
        Assert.Contains("code_verifier=", handler.Form, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Redirect_WithRefusal_Fails()
    {
        var handler = new TokenHandler();
        var flow = new GoogleSignInFlow(new HttpClient(handler), "id", "secret");
        var browsing = Task.CompletedTask;

        var result = await flow.RunAsync(
            uri => browsing = Task.Run(() => RedirectAsync(uri, "error=access_denied")));
        await browsing;

        Assert.Equal(GoogleSignInError.Failed, result.Error);
        Assert.Empty(handler.Form);
    }

    [Fact]
    public async Task NoRedirect_TimesOut()
    {
        var flow = new GoogleSignInFlow(new HttpClient(), "id", "secret", TimeSpan.FromMilliseconds(100));

        var result = await flow.RunAsync(_ => { });

        Assert.Equal(GoogleSignInError.TimedOut, result.Error);
    }
}

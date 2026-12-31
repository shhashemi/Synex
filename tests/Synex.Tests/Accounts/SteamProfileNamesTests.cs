using System.Net;
using Synex.Core.Accounts;
using Xunit;

namespace Synex.Tests.Accounts;

public sealed class SteamProfileNamesTests : IDisposable
{
    private const string Id = "76561198083722517";

    // Made-up samples of the two XML answers.
    private const string Found =
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?><profile><steamID><![CDATA[Some <Player>]]></steamID></profile>";

    private const string Missing = "<response><error><![CDATA[Not found.]]></error></response>";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "synex-names-" + Guid.NewGuid());
    private readonly ManualTime _time = new();
    private readonly List<TimeSpan> _waits = [];
    private bool _allowed = true;

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task Sends_nothing_without_consent()
    {
        _allowed = false;
        var server = new Server((HttpStatusCode.OK, Found));

        Assert.Null(await Lookup(server).GetAsync(Id));
        Assert.Equal(0, server.Requests);
    }

    [Fact]
    public async Task Found_name_is_cached_until_it_expires_or_is_cleared()
    {
        var server = new Server((HttpStatusCode.OK, Found));
        var lookup = Lookup(server);

        Assert.Equal("Some <Player>", await lookup.GetAsync(Id));
        Assert.Equal("Some <Player>", await lookup.GetAsync(Id));
        Assert.Equal(1, server.Requests);

        _time.Now += AccountNameCache.FoundLifetime;
        await lookup.GetAsync(Id);
        Assert.Equal(2, server.Requests);

        new AccountNameCache(_directory, _time).Clear();
        await lookup.GetAsync(Id);
        Assert.Equal(3, server.Requests);
    }

    [Fact]
    public async Task Unknown_account_is_cached_for_a_shorter_time()
    {
        var server = new Server((HttpStatusCode.OK, Missing));
        var lookup = Lookup(server);

        Assert.Null(await lookup.GetAsync(Id));
        Assert.Null(await lookup.GetAsync(Id));
        Assert.Equal(1, server.Requests);

        _time.Now += AccountNameCache.MissingLifetime;
        await lookup.GetAsync(Id);
        Assert.Equal(2, server.Requests);
    }

    [Fact]
    public async Task Retries_with_backoff_when_steam_is_busy()
    {
        var server = new Server(
            (HttpStatusCode.TooManyRequests, ""), (HttpStatusCode.BadGateway, ""), (HttpStatusCode.OK, Found));

        Assert.Equal("Some <Player>", await Lookup(server).GetAsync(Id));
        Assert.Equal(3, server.Requests);
        Assert.Equal([TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)], _waits);
    }

    [Fact]
    public async Task Failures_give_no_name_and_are_not_cached()
    {
        var server = new Server((HttpStatusCode.InternalServerError, ""));
        var lookup = Lookup(server);

        Assert.Null(await lookup.GetAsync(Id));
        Assert.Equal(SteamProfileNames.Attempts, server.Requests);
        Assert.False(new AccountNameCache(_directory, _time).TryGet("steam:" + Id, out _));
    }

    [Fact]
    public async Task Requests_are_spaced_out()
    {
        var server = new Server((HttpStatusCode.OK, Found));
        var lookup = Lookup(server);

        await lookup.GetAsync(Id);
        await lookup.GetAsync("76561197960265729");

        Assert.Equal([SteamProfileNames.RequestSpacing], _waits);
    }

    private SteamProfileNames Lookup(Server server) => new(
        new HttpClient(server),
        new AccountNameCache(_directory, _time),
        () => _allowed,
        _time,
        (wait, _) =>
        {
            // Spacing also follows a backoff, but is zero once time has passed.
            _waits.Add(wait);
            _time.Now += wait;
            return Task.CompletedTask;
        });

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    // Answers in order, then repeats the last answer.
    private sealed class Server(params (HttpStatusCode Status, string Body)[] answers) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var (status, body) = answers[Math.Min(Requests++, answers.Length - 1)];
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}

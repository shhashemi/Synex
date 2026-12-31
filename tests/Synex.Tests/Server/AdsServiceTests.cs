using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Ads;
using Synex.Server.Data;
using Xunit;

namespace Synex.Tests.Server;

public sealed class AdsServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;
    private readonly FakeTime _time = new();
    private readonly AdsService _service;

    public AdsServiceTests()
    {
        _connection.Open();
        _context = new SynexDbContext(new DbContextOptionsBuilder<SynexDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
        _service = new AdsService(_context, _time);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task List_ReturnsOnlyRunningSafeAds()
    {
        var now = _time.GetUtcNow();
        await AddAsync(NewAd("running"));
        await AddAsync(NewAd("off", a => a.IsActive = false));
        await AddAsync(NewAd("future", a => a.StartsAtUtc = now.AddDays(1)));
        await AddAsync(NewAd("over", a => a.EndsAtUtc = now));
        await AddAsync(NewAd("plain http", a => a.TargetUrl = "http://example.com"));

        var ads = await _service.ListAsync();

        Assert.Equal("running", Assert.Single(ads).Title);
    }

    [Fact]
    public async Task List_ShowsTheSameAdsToEveryAccount()
    {
        await AddAsync(NewAd("running"));
        var user = new User { Email = "any@example.com" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        Assert.Single(await _service.ListAsync());
    }

    [Fact]
    public async Task Track_RecordsEventsOfRunningAdsOnly()
    {
        var running = await AddAsync(NewAd("running"));
        var off = await AddAsync(NewAd("off", a => a.IsActive = false));

        Assert.True(await _service.TrackAsync(running.Id, AdEventType.Click));
        Assert.False(await _service.TrackAsync(off.Id, AdEventType.Click));
        Assert.False(await _service.TrackAsync(Guid.NewGuid(), AdEventType.Impression));
        Assert.Equal(running.Id, (await _context.AdEvents.SingleAsync()).AdId);
    }

    private static Ad NewAd(string title, Action<Ad>? change = null)
    {
        var ad = new Ad
        {
            Title = title,
            ImageUrl = "https://example.com/ad.png",
            TargetUrl = "https://example.com",
            IsActive = true,
        };
        change?.Invoke(ad);
        return ad;
    }

    private async Task<Ad> AddAsync(Ad ad)
    {
        _context.Ads.Add(ad);
        await _context.SaveChangesAsync();
        return ad;
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

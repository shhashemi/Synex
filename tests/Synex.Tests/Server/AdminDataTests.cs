using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Admin;
using Synex.Server.Data;
using Xunit;

namespace Synex.Tests.Server;

public sealed class AdminDataTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;
    private readonly AdminData _data;
    private readonly User _user = new() { Email = "a@example.com" };

    public AdminDataTests()
    {
        _connection.Open();
        _context = new SynexDbContext(new DbContextOptionsBuilder<SynexDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
        _context.Users.AddRange(_user, new User { Email = "b@example.com" });
        _context.Profiles.Add(new Profile { Owner = _user, GameId = "cs2", Name = "p", Content = "{}" });
        _context.SaveChanges();
        _data = new AdminData(_context, TimeProvider.System);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task FindUsers_SearchesByPartOfTheAddress()
    {
        var (rows, hasMore) = await _data.FindUsersAsync(" A@EXAMPLE ", 1);

        var row = Assert.Single(rows);
        Assert.Equal((_user.Id, 1), (row.Id, row.Profiles));
        Assert.False(hasMore);
    }

    [Fact]
    public async Task SetUserPlan_GrantsProAndRefusesPastDays()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.False(await _data.SetUserPlanAsync(_user.Id, Plan.ProId, today.AddDays(-2)));
        Assert.False(await _data.SetUserPlanAsync(_user.Id, 99, null));
        Assert.True(await _data.SetUserPlanAsync(_user.Id, Plan.ProId, today.AddDays(30)));

        var stats = await _data.GetStatsAsync();
        Assert.Equal((2, 1, 1), (stats.Users, stats.ProUsers, stats.Profiles));
    }

    [Fact]
    public async Task SetPlanLimits_SavesOnlySensibleValues()
    {
        Assert.False(await _data.SetPlanLimitsAsync(Plan.FreeId, -1, 2, true));
        Assert.True(await _data.SetPlanLimitsAsync(Plan.FreeId, 7, 3, false));

        var plan = await _context.Plans.AsNoTracking().SingleAsync(p => p.Id == Plan.FreeId);
        Assert.Equal((7, 3, false), (plan.MaxProfiles, plan.MaxGameAccounts, plan.ShowsAds));
    }
}

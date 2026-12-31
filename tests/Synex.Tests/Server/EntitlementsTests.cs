using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;
using Synex.Server.Plans;
using Xunit;

namespace Synex.Tests.Server;

public sealed class EntitlementsTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;

    public EntitlementsTests()
    {
        _connection.Open();
        _context = new SynexDbContext(new DbContextOptionsBuilder<SynexDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Theory]
    [InlineData(Plan.FreeId, null, "Free")]
    [InlineData(Plan.ProId, null, "Pro")]
    [InlineData(Plan.ProId, 1, "Pro")]
    [InlineData(Plan.ProId, -1, "Free")]
    [InlineData(Plan.ProId, 0, "Free")]
    public async Task GetEntitlements_UsesThePlanInForce(int planId, int? expiresInDays, string expected)
    {
        var user = new User
        {
            Email = "a@example.com",
            PlanId = planId,
            PlanExpiresAtUtc = expiresInDays is { } days ? Now.AddDays(days) : null,
            CreatedAtUtc = Now,
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var entitlements = await _context.GetEntitlementsAsync(user.Id, Now);

        Assert.Equal(expected, entitlements?.Plan);
        Assert.Equal(expected == "Free", entitlements?.ShowsAds);
        Assert.Equal(0, entitlements?.ProfileCount);
    }

    [Fact]
    public async Task GetEntitlements_IsNullForAnUnknownUser() =>
        Assert.Null(await _context.GetEntitlementsAsync(Guid.NewGuid(), Now));
}

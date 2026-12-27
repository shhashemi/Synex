using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Data;
using Xunit;

namespace Synex.Tests.Server;

public sealed class SynexDbContextTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;

    public SynexDbContextTests()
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

    [Fact]
    public void Schema_SeedsBothPlans() =>
        Assert.Equal(new[] { "Free", "Pro" }, _context.Plans.OrderBy(p => p.Id).Select(p => p.Name).ToArray());

    [Fact]
    public void Users_EmailIsUnique()
    {
        _context.Users.AddRange(NewUser("a@example.com"), NewUser("a@example.com"));

        Assert.Throws<DbUpdateException>(() => _context.SaveChanges());
    }

    [Fact]
    public void Timestamps_CanBeComparedInQueries()
    {
        _context.Users.Add(NewUser("a@example.com"));
        _context.SaveChanges();

        Assert.Equal(1, _context.Users.Count(u => u.CreatedAtUtc < Now.AddDays(1)));
        Assert.Equal(0, _context.Users.Count(u => u.CreatedAtUtc > Now.AddDays(1)));
    }

    [Fact]
    public void ShareCodes_AreUniqueUntilRevoked()
    {
        var profile = new Profile
        {
            Owner = NewUser("a@example.com"),
            GameId = "cs2",
            Name = "p",
            Content = "{}",
        };
        var first = new ShareCode { Profile = profile, Code = "123456", RevokedAtUtc = Now };
        _context.ShareCodes.AddRange(first, new ShareCode { Profile = profile, Code = "123456" });
        _context.SaveChanges();

        _context.ShareCodes.Add(new ShareCode { Profile = profile, Code = "123456" });

        Assert.Throws<DbUpdateException>(() => _context.SaveChanges());
    }

    [Fact]
    public void Model_IsValidForPostgres()
    {
        var options = new DbContextOptionsBuilder<SynexDbContext>().UseNpgsql("Host=localhost").Options;
        using var context = new SynexDbContext(options);

        // Builds the DDL without connecting.
        Assert.Contains("ShareCodes", context.Database.GenerateCreateScript(), StringComparison.Ordinal);
    }

    private static User NewUser(string email) => new() { Email = email, CreatedAtUtc = Now };
}

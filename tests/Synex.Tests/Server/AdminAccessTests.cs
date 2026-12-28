using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Admin;
using Synex.Server.Data;
using Xunit;

namespace Synex.Tests.Server;

public sealed class AdminAccessTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;
    private readonly AdminAccess _access;

    public AdminAccessTests()
    {
        _connection.Open();
        _context = new SynexDbContext(new DbContextOptionsBuilder<SynexDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
        _context.Users.AddRange(
            new User { Email = "flagged@example.com", IsAdmin = true },
            new User { Email = "user@example.com" });
        _context.SaveChanges();
        _access = new AdminAccess(_context, new AdminOptions { Emails = ["Owner@Example.com"] });
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Theory]
    [InlineData("owner@example.com", true)]
    [InlineData(" OWNER@example.com ", true)]
    [InlineData("flagged@example.com", true)]
    [InlineData("user@example.com", false)]
    [InlineData("nobody@example.com", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public async Task IsAdmin_AcceptsOnlyConfiguredOrFlaggedAddresses(string? email, bool expected) =>
        Assert.Equal(expected, await _access.IsAdminAsync(email));
}

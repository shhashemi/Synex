using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Synex.Server.Auth;
using Synex.Server.Data;
using Xunit;

namespace Synex.Tests.Server;

public sealed class TokenServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;
    private readonly JwtOptions _options = new() { AccessTokenMinutes = 15, RefreshTokenDays = 30 };
    private readonly FakeTime _time = new();
    private readonly TokenService _service;
    private readonly User _user;

    public TokenServiceTests()
    {
        _connection.Open();
        _context = new SynexDbContext(new DbContextOptionsBuilder<SynexDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();

        var signingKey = new SymmetricSecurityKey(new byte[32]);
        _service = new TokenService(_context, _options, signingKey, _time);

        _user = new User { Id = Guid.NewGuid(), Email = "a@example.com", CreatedAtUtc = _time.GetUtcNow() };
        _context.Users.Add(_user);
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task IssueTokensAsync_ReturnsAUsableTokenPair()
    {
        var result = await _service.IssueTokensAsync(_user);

        Assert.NotEmpty(result.AccessToken);
        Assert.NotEmpty(result.RefreshToken);
        Assert.Equal(_time.GetUtcNow().AddMinutes(_options.AccessTokenMinutes), result.AccessTokenExpiresAtUtc);

        var stored = await _context.RefreshTokens.SingleAsync();
        Assert.Equal(_user.Id, stored.UserId);
        Assert.NotEqual(result.RefreshToken, stored.TokenHash); // only the hash is kept
    }

    [Fact]
    public async Task RefreshAsync_RotatesTheToken()
    {
        var first = await _service.IssueTokensAsync(_user);

        var second = await _service.RefreshAsync(first.RefreshToken);

        Assert.NotNull(second);
        Assert.NotEqual(first.RefreshToken, second!.RefreshToken);
        Assert.Null(await _service.RefreshAsync(first.RefreshToken)); // the old one no longer works
    }

    [Fact]
    public async Task RefreshAsync_RejectsAnExpiredToken()
    {
        var first = await _service.IssueTokensAsync(_user);
        _time.Now += TimeSpan.FromDays(_options.RefreshTokenDays + 1);

        Assert.Null(await _service.RefreshAsync(first.RefreshToken));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-real-token")]
    public async Task RefreshAsync_RejectsUnknownTokens(string? token) =>
        Assert.Null(await _service.RefreshAsync(token));

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

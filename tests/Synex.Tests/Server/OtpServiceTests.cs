using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Synex.Server.Auth;
using Synex.Server.Data;
using Synex.Server.Email;
using Xunit;

namespace Synex.Tests.Server;

public sealed class OtpServiceTests : IDisposable
{
    private const string Email = "a@example.com";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;
    private readonly FakeSender _sender = new();
    private readonly FakeTime _time = new();
    private readonly OtpService _service;

    public OtpServiceTests()
    {
        _connection.Open();
        _context = new SynexDbContext(new DbContextOptionsBuilder<SynexDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
        _service = new OtpService(
            _context, _sender, new OtpHasher(new byte[32]), _time, NullLogger<OtpService>.Instance);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Verify_AcceptsTheCodeOnce()
    {
        Assert.Equal(OtpRequestResult.Sent, await _service.RequestAsync(" A@Example.com "));

        var user = await _service.VerifyAsync(Email, _sender.LastCode);

        Assert.Equal(Email, user?.Email);
        Assert.Null(await _service.VerifyAsync(Email, _sender.LastCode));
    }

    [Fact]
    public async Task Verify_LocksTheCodeAfterTooManyGuesses()
    {
        await _service.RequestAsync(Email);
        var wrong = _sender.LastCode == "000000" ? "000001" : "000000";

        for (var i = 0; i < OtpService.MaxAttempts; i++)
        {
            Assert.Null(await _service.VerifyAsync(Email, wrong));
        }

        Assert.Null(await _service.VerifyAsync(Email, _sender.LastCode));
    }

    [Fact]
    public async Task Verify_RejectsAnExpiredCode()
    {
        await _service.RequestAsync(Email);
        _time.Now += OtpService.Lifetime;

        Assert.Null(await _service.VerifyAsync(Email, _sender.LastCode));
    }

    [Fact]
    public async Task Request_LimitsResendsPerAddress()
    {
        await _service.RequestAsync(Email);
        Assert.Equal(OtpRequestResult.TooMany, await _service.RequestAsync(Email));

        for (var i = 1; i < OtpService.MaxCodesPerHour; i++)
        {
            _time.Now += TimeSpan.FromMinutes(2);
            Assert.Equal(OtpRequestResult.Sent, await _service.RequestAsync(Email));
        }

        _time.Now += TimeSpan.FromMinutes(2);
        Assert.Equal(OtpRequestResult.TooMany, await _service.RequestAsync(Email));
    }

    [Fact]
    public async Task Request_DoesNotCountAFailedSend()
    {
        _sender.Fail = true;
        Assert.Equal(OtpRequestResult.SendFailed, await _service.RequestAsync(Email));

        _sender.Fail = false;
        Assert.Equal(OtpRequestResult.Sent, await _service.RequestAsync(Email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-address")]
    [InlineData("Name <a@example.com>")]
    [InlineData("\"a b\"@example.com")]
    public async Task Request_RejectsOtherThanPlainAddresses(string? email) =>
        Assert.Equal(OtpRequestResult.InvalidEmail, await _service.RequestAsync(email));

    private sealed class FakeSender : IEmailSender
    {
        public bool Fail { get; set; }

        public string LastCode { get; private set; } = string.Empty;

        public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken = default)
        {
            if (Fail)
            {
                throw new InvalidOperationException("offline");
            }

            LastCode = Regex.Match(body, "[0-9]{6}").Value;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

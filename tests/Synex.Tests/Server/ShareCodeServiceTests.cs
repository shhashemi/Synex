using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Server.Data;
using Synex.Server.Profiles;
using Xunit;

namespace Synex.Tests.Server;

public sealed class ShareCodeServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;
    private readonly FakeTime _time = new();
    private readonly ProfilesService _profiles;
    private readonly ShareCodeService _service;
    private readonly User _owner;
    private readonly User _redeemer;
    private readonly Guid _profileId;

    public ShareCodeServiceTests()
    {
        _connection.Open();
        _context = new SynexDbContext(new DbContextOptionsBuilder<SynexDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
        _profiles = new ProfilesService(_context, _time);
        _service = new ShareCodeService(_context, _profiles, _time);

        _owner = new User { Id = Guid.NewGuid(), Email = "owner@example.com", CreatedAtUtc = _time.GetUtcNow() };
        _redeemer = new User { Id = Guid.NewGuid(), Email = "redeemer@example.com", CreatedAtUtc = _time.GetUtcNow() };
        _context.Users.AddRange(_owner, _redeemer);
        _context.SaveChanges();

        var (_, created) = _profiles.CreateAsync(_owner.Id, "cs2", "shared profile", ValidContent()).GetAwaiter().GetResult();
        _profileId = created!.Id;
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private static string ValidContent(string rawText = "fps_max 300") =>
        ProfileStorage.Serialize(GameProfile.Create(
            "local-id", "cs2", "shared profile", DateTimeOffset.UnixEpoch,
            [new ProfileDocument(new DocumentKind("config"), rawText)]));

    [Fact]
    public async Task GenerateAsync_RejectsAProfileTheCallerDoesNotOwn()
    {
        var (result, share) = await _service.GenerateAsync(_redeemer.Id, _profileId, null);

        Assert.Equal(ShareCodeResult.ProfileNotFound, result);
        Assert.Null(share);
    }

    [Fact]
    public async Task GenerateAsync_ReturnsASixDigitCodeWithTheDefaultLifetime()
    {
        var (result, share) = await _service.GenerateAsync(_owner.Id, _profileId, null);

        Assert.Equal(ShareCodeResult.Ok, result);
        Assert.Equal(6, share!.Code.Length);
        Assert.True(share.Code.All(char.IsDigit));
        Assert.Equal(_time.GetUtcNow().AddDays(ShareCodeService.DefaultLifetimeDays), share.ExpiresAtUtc);
    }

    [Fact]
    public async Task GenerateAsync_ClampsTheRequestedLifetimeToTheMax()
    {
        var (_, share) = await _service.GenerateAsync(_owner.Id, _profileId, 9999);

        Assert.Equal(_time.GetUtcNow().AddDays(ShareCodeService.MaxLifetimeDays), share!.ExpiresAtUtc);
    }

    [Fact]
    public async Task RedeemAsync_ImportsACopyForTheRedeemer()
    {
        var (_, share) = await _service.GenerateAsync(_owner.Id, _profileId, null);

        var (result, imported) = await _service.RedeemAsync(_redeemer.Id, share!.Code);

        Assert.Equal(ShareCodeResult.Ok, result);
        var detail = await _profiles.GetAsync(_redeemer.Id, imported!.Id);
        Assert.Equal("shared profile", detail?.Name);
        Assert.Equal(ValidContent(), detail?.Content);
    }

    [Fact]
    public async Task RedeemAsync_CountsEachRedemption()
    {
        var (_, share) = await _service.GenerateAsync(_owner.Id, _profileId, null);

        await _service.RedeemAsync(_redeemer.Id, share!.Code);
        var again = new User { Id = Guid.NewGuid(), Email = "third@example.com", CreatedAtUtc = _time.GetUtcNow() };
        _context.Users.Add(again);
        await _context.SaveChangesAsync();
        await _service.RedeemAsync(again.Id, share.Code);

        var listed = await _service.ListAsync(_owner.Id, _profileId);
        Assert.Equal(2, listed.Single().RedeemCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("000000")]
    public async Task RedeemAsync_RejectsAnUnknownCode(string? code)
    {
        var (result, profile) = await _service.RedeemAsync(_redeemer.Id, code);

        Assert.Equal(ShareCodeResult.CodeNotFound, result);
        Assert.Null(profile);
    }

    [Fact]
    public async Task RedeemAsync_RejectsAnExpiredCode()
    {
        var (_, share) = await _service.GenerateAsync(_owner.Id, _profileId, 1);
        _time.Now += TimeSpan.FromDays(2);

        var (result, _) = await _service.RedeemAsync(_redeemer.Id, share!.Code);
        Assert.Equal(ShareCodeResult.CodeNotFound, result);
    }

    [Fact]
    public async Task RedeemAsync_RejectsARevokedCode()
    {
        var (_, share) = await _service.GenerateAsync(_owner.Id, _profileId, null);
        await _service.RevokeAsync(_owner.Id, share!.Id);

        var (result, _) = await _service.RedeemAsync(_redeemer.Id, share.Code);
        Assert.Equal(ShareCodeResult.CodeNotFound, result);
    }

    [Fact]
    public async Task RedeemAsync_StopsAtTheRedeemersPlanLimit()
    {
        var (_, share) = await _service.GenerateAsync(_owner.Id, _profileId, null);
        var limit = await _context.Plans.Where(p => p.Id == Plan.FreeId).Select(p => p.MaxProfiles).SingleAsync();

        for (var i = 0; i < limit; i++)
        {
            Assert.Equal(ProfileWriteResult.Ok, (await _profiles.CreateAsync(_redeemer.Id, "cs2", $"p{i}", ValidContent())).Result);
        }

        var (result, profile) = await _service.RedeemAsync(_redeemer.Id, share!.Code);
        Assert.Equal(ShareCodeResult.LimitReached, result);
        Assert.Null(profile);
    }

    [Fact]
    public async Task RevokeAsync_RejectsSomeoneElsesShareCode()
    {
        var (_, share) = await _service.GenerateAsync(_owner.Id, _profileId, null);

        Assert.Equal(ShareCodeResult.NotFound, await _service.RevokeAsync(_redeemer.Id, share!.Id));
    }

    [Fact]
    public async Task RevokeAsync_RemovesItFromTheActiveList()
    {
        var (_, share) = await _service.GenerateAsync(_owner.Id, _profileId, null);

        Assert.Equal(ShareCodeResult.Ok, await _service.RevokeAsync(_owner.Id, share!.Id));
        Assert.Empty(await _service.ListAsync(_owner.Id, _profileId));
    }

    [Fact]
    public async Task ListAsync_OmitsExpiredCodes()
    {
        await _service.GenerateAsync(_owner.Id, _profileId, 1);
        _time.Now += TimeSpan.FromDays(2);

        Assert.Empty(await _service.ListAsync(_owner.Id, _profileId));
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

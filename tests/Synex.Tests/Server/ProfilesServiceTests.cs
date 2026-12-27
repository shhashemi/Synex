using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Server.Data;
using Synex.Server.Profiles;
using Xunit;

namespace Synex.Tests.Server;

public sealed class ProfilesServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SynexDbContext _context;
    private readonly FakeTime _time = new();
    private readonly ProfilesService _service;
    private readonly User _user;

    public ProfilesServiceTests()
    {
        _connection.Open();
        _context = new SynexDbContext(new DbContextOptionsBuilder<SynexDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
        _service = new ProfilesService(_context, _time);

        _user = new User { Id = Guid.NewGuid(), Email = "a@example.com", CreatedAtUtc = _time.GetUtcNow() };
        _context.Users.Add(_user);
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private static string ValidContent(string rawText = "fps_max 300") =>
        ProfileStorage.Serialize(GameProfile.Create(
            "local-id", "cs2", "My profile", DateTimeOffset.UnixEpoch,
            [new ProfileDocument(new DocumentKind("config"), rawText)]));

    [Theory]
    [InlineData(null, "name", "content", ProfileValidationError.InvalidGameId)]
    [InlineData("", "name", "content", ProfileValidationError.InvalidGameId)]
    [InlineData("cs2", null, "content", ProfileValidationError.InvalidName)]
    [InlineData("cs2", "name", null, ProfileValidationError.EmptyContent)]
    [InlineData("cs2", "name", "{not json", ProfileValidationError.InvalidContent)]
    public void Validate_RejectsBadFields(string? gameId, string? name, string? content, ProfileValidationError expected) =>
        Assert.Equal(expected, ProfilesService.Validate(gameId, name, content));

    [Fact]
    public void Validate_RejectsAGameIdThatIsTooLong() =>
        Assert.Equal(ProfileValidationError.InvalidGameId, ProfilesService.Validate(new string('x', 33), "name", "content"));

    [Fact]
    public void Validate_RejectsContentOverTheSizeCap()
    {
        var huge = ValidContent(new string('x', ProfilesService.MaxContentBytes));
        Assert.Equal(ProfileValidationError.ContentTooLarge, ProfilesService.Validate("cs2", "name", huge));
    }

    [Fact]
    public void Validate_RejectsAnUnredactedIdentifier()
    {
        var content = ValidContent("account \"76561198012345678\"");
        Assert.Equal(ProfileValidationError.NotSanitized, ProfilesService.Validate("cs2", "name", content));
    }

    [Fact]
    public void Validate_AcceptsASanitizedProfile() =>
        Assert.Equal(ProfileValidationError.None, ProfilesService.Validate("cs2", "name", ValidContent()));

    [Fact]
    public async Task CreateAsync_ThenGetAsync_RoundTrips()
    {
        var (result, created) = await _service.CreateAsync(_user.Id, "cs2", "My profile", ValidContent());

        Assert.Equal(ProfileWriteResult.Ok, result);
        var detail = await _service.GetAsync(_user.Id, created!.Id);
        Assert.Equal("My profile", detail?.Name);
        Assert.Equal(ValidContent(), detail?.Content);
    }

    [Fact]
    public async Task CreateAsync_StopsAtThePlanLimit()
    {
        var limit = await _context.Plans.Where(p => p.Id == Plan.FreeId).Select(p => p.MaxProfiles).SingleAsync();

        for (var i = 0; i < limit; i++)
        {
            var (result, _) = await _service.CreateAsync(_user.Id, "cs2", $"profile {i}", ValidContent());
            Assert.Equal(ProfileWriteResult.Ok, result);
        }

        var (overLimit, profile) = await _service.CreateAsync(_user.Id, "cs2", "one too many", ValidContent());
        Assert.Equal(ProfileWriteResult.LimitReached, overLimit);
        Assert.Null(profile);
    }

    [Fact]
    public async Task GetAsync_DoesNotReturnSomeoneElsesProfile()
    {
        var other = new User { Id = Guid.NewGuid(), Email = "b@example.com", CreatedAtUtc = _time.GetUtcNow() };
        _context.Users.Add(other);
        await _context.SaveChangesAsync();

        var (_, created) = await _service.CreateAsync(_user.Id, "cs2", "mine", ValidContent());

        Assert.Null(await _service.GetAsync(other.Id, created!.Id));
    }

    [Fact]
    public async Task UpdateAsync_ChangesTheStoredProfile()
    {
        var (_, created) = await _service.CreateAsync(_user.Id, "cs2", "first", ValidContent());

        var (result, updated) = await _service.UpdateAsync(_user.Id, created!.Id, "cs2", "second", ValidContent("fps_max 400"));

        Assert.Equal(ProfileWriteResult.Ok, result);
        Assert.Equal("second", updated?.Name);
    }

    [Fact]
    public async Task UpdateAsync_RejectsSomeoneElsesProfile()
    {
        var other = new User { Id = Guid.NewGuid(), Email = "b@example.com", CreatedAtUtc = _time.GetUtcNow() };
        _context.Users.Add(other);
        await _context.SaveChangesAsync();

        var (_, created) = await _service.CreateAsync(_user.Id, "cs2", "mine", ValidContent());

        var (result, _) = await _service.UpdateAsync(other.Id, created!.Id, "cs2", "stolen", ValidContent());
        Assert.Equal(ProfileWriteResult.NotFound, result);
    }

    [Fact]
    public async Task DeleteAsync_RemovesOnlyTheOwnersProfile()
    {
        var (_, created) = await _service.CreateAsync(_user.Id, "cs2", "mine", ValidContent());

        Assert.False(await _service.DeleteAsync(Guid.NewGuid(), created!.Id));
        Assert.True(await _service.DeleteAsync(_user.Id, created.Id));
        Assert.Null(await _service.GetAsync(_user.Id, created.Id));
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

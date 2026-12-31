using System.Net;
using System.Net.Http.Json;
using Synex.Core.Online;
using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Synex.Shared.Auth;
using Synex.Shared.Profiles;
using Xunit;

namespace Synex.Tests.Profiles;

public sealed class ProfileSyncServiceTests : IDisposable
{
    private readonly string _profilesDir = Path.Combine(Path.GetTempPath(), "synex-sync-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_profilesDir))
        {
            Directory.Delete(_profilesDir, recursive: true);
        }
    }

    private sealed class MemoryTokenStore : ITokenStore
    {
        public AuthTokens? Tokens { get; set; } = new("access", "refresh");

        public Task<AuthTokens?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Tokens);

        public Task SaveAsync(AuthTokens tokens, CancellationToken cancellationToken = default)
        {
            Tokens = tokens;
            return Task.CompletedTask;
        }

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            Tokens = null;
            return Task.CompletedTask;
        }
    }

    /// <summary>A tiny stand-in for F4's server store: assigns its own ids, like <c>ProfilesService.CreateAsync</c> does.</summary>
    private sealed class FakeServer
    {
        private readonly Dictionary<Guid, (string GameId, string Name, string Content, DateTimeOffset UpdatedAtUtc)> _records = [];

        public Func<DateTimeOffset> Clock { get; set; } = () => DateTimeOffset.UtcNow;

        public IReadOnlyCollection<Guid> Ids => _records.Keys;

        public Guid OnlyId => _records.Keys.Single();

        public Guid Create(string gameId, string name, string content, DateTimeOffset updatedAtUtc)
        {
            var id = Guid.NewGuid();
            _records[id] = (gameId, name, content, updatedAtUtc);
            return id;
        }

        public void Update(Guid id, string gameId, string name, string content, DateTimeOffset updatedAtUtc) =>
            _records[id] = (gameId, name, content, updatedAtUtc);

        public void Remove(Guid id) => _records.Remove(id);

        public HttpResponseMessage Handle(HttpRequestMessage request)
        {
            var path = request.RequestUri!.AbsolutePath;

            if (request.Method == HttpMethod.Get && path == "/api/profiles")
            {
                return Json(_records
                    .Select(r => new ProfileSummary(r.Key, r.Value.GameId, r.Value.Name, r.Value.UpdatedAtUtc, r.Value.UpdatedAtUtc))
                    .ToList());
            }

            if (request.Method == HttpMethod.Get && path.StartsWith("/api/profiles/"))
            {
                var id = Guid.Parse(path["/api/profiles/".Length..]);
                return _records.TryGetValue(id, out var record)
                    ? Json(new ProfileDetail(id, record.GameId, record.Name, record.Content, record.UpdatedAtUtc, record.UpdatedAtUtc))
                    : new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            if (request.Method == HttpMethod.Post && path == "/api/profiles")
            {
                var body = ReadBody(request);
                var id = Create(body.GameId!, body.Name!, body.Content!, Clock());
                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = JsonContent.Create(ToSummary(id)),
                };
            }

            if (request.Method == HttpMethod.Put && path.StartsWith("/api/profiles/"))
            {
                var id = Guid.Parse(path["/api/profiles/".Length..]);
                if (!_records.ContainsKey(id))
                {
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                }

                var body = ReadBody(request);
                Update(id, body.GameId!, body.Name!, body.Content!, Clock());
                return Json(ToSummary(id));
            }

            throw new InvalidOperationException($"Unexpected request: {request.Method} {path}");
        }

        private ProfileSummary ToSummary(Guid id)
        {
            var record = _records[id];
            return new ProfileSummary(id, record.GameId, record.Name, record.UpdatedAtUtc, record.UpdatedAtUtc);
        }

        private static ProfileUploadRequest ReadBody(HttpRequestMessage request) =>
            request.Content!.ReadFromJsonAsync<ProfileUploadRequest>().GetAwaiter().GetResult()!;

        private static HttpResponseMessage Json<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
    }

    private sealed class FakeHandler(FakeServer server) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Yield();
            return server.Handle(request);
        }
    }

    private ProfileSyncService CreateService(FakeServer server, out ProfileRepository repository)
    {
        var fileSystem = new PhysicalFileSystem();
        repository = new ProfileRepository(_profilesDir, fileSystem);
        var linkStore = new SyncLinkStore(Path.Combine(_profilesDir, "sync-links.json"), fileSystem);
        var http = new HttpClient(new FakeHandler(server)) { BaseAddress = new Uri("https://server.test/") };
        var apiClient = new SynexApiClient(http, new MemoryTokenStore());
        return new ProfileSyncService(repository, apiClient, linkStore);
    }

    private static GameProfile NewLocalProfile(string name, DateTimeOffset updatedAtUtc) =>
        GameProfile.Create(
            Guid.NewGuid().ToString(),
            "cs2",
            name,
            updatedAtUtc,
            [new ProfileDocument(new DocumentKind("config"), "raw")]);

    [Fact]
    public async Task LocalOnlyProfile_IsUploadedAndLinked()
    {
        var sync = CreateService(new FakeServer(), out var repository);
        repository.Save(NewLocalProfile("Aim config", DateTimeOffset.UtcNow));

        var report = await sync.SyncAsync();

        Assert.Equal(ProfileSyncOutcome.UploadedNew, Assert.Single(report.Results).Outcome);
    }

    [Fact]
    public async Task SecondSync_WithNoChanges_IsUnchanged()
    {
        var sync = CreateService(new FakeServer(), out var repository);
        repository.Save(NewLocalProfile("Aim config", DateTimeOffset.UtcNow));
        await sync.SyncAsync();

        var report = await sync.SyncAsync();

        Assert.Equal(ProfileSyncOutcome.Unchanged, Assert.Single(report.Results).Outcome);
    }

    [Fact]
    public async Task LocalEditAfterFirstSync_IsUploadedAsUpdate()
    {
        var sync = CreateService(new FakeServer(), out var repository);
        var profile = NewLocalProfile("Aim config", DateTimeOffset.UtcNow.AddMinutes(-10));
        repository.Save(profile);
        await sync.SyncAsync();

        repository.Save(profile.WithName("Aim config v2", DateTimeOffset.UtcNow));
        var report = await sync.SyncAsync();

        Assert.Equal(ProfileSyncOutcome.UploadedUpdate, Assert.Single(report.Results).Outcome);
    }

    [Fact]
    public async Task RemoteEditAfterFirstSync_IsDownloaded()
    {
        var server = new FakeServer();
        var sync = CreateService(server, out var repository);
        var profile = NewLocalProfile("Aim config", DateTimeOffset.UtcNow.AddMinutes(-10));
        repository.Save(profile);
        await sync.SyncAsync();

        // Another device loads the same profile (same embedded Id), renames it and re-uploads.
        var edited = profile.WithName("Aim config (laptop)", DateTimeOffset.UtcNow);
        server.Update(server.OnlyId, edited.GameId, edited.Name, ProfileStorage.Serialize(edited), DateTimeOffset.UtcNow.AddMinutes(5));

        var report = await sync.SyncAsync();

        Assert.Equal(ProfileSyncOutcome.DownloadedUpdate, Assert.Single(report.Results).Outcome);
        Assert.Equal("Aim config (laptop)", Assert.Single(repository.List()).Name);
    }

    [Fact]
    public async Task ConflictingEdits_NewerSideWins()
    {
        var server = new FakeServer();
        var sync = CreateService(server, out var repository);
        var profile = NewLocalProfile("Aim config", DateTimeOffset.UtcNow.AddMinutes(-10));
        repository.Save(profile);
        await sync.SyncAsync();

        // Local changes first (older), then the server record changes later (newer) before the next sync.
        var localEdit = profile.WithName("Local edit", DateTimeOffset.UtcNow.AddMinutes(1));
        repository.Save(localEdit);
        var remoteEdit = profile.WithName("Remote edit", DateTimeOffset.UtcNow.AddMinutes(2));
        server.Update(server.OnlyId, remoteEdit.GameId, remoteEdit.Name, ProfileStorage.Serialize(remoteEdit), DateTimeOffset.UtcNow.AddMinutes(3));

        var report = await sync.SyncAsync();

        Assert.Equal(ProfileSyncOutcome.ConflictKeptRemote, Assert.Single(report.Results).Outcome);
        Assert.Equal("Remote edit", Assert.Single(repository.List()).Name);
    }

    [Fact]
    public async Task OrphanRemoteProfile_IsDownloadedAsNew()
    {
        var server = new FakeServer();
        var sync = CreateService(server, out var repository);
        var content = ProfileStorage.Serialize(NewLocalProfile("From another PC", DateTimeOffset.UtcNow));
        server.Create("r6", "From another PC", content, DateTimeOffset.UtcNow);

        var report = await sync.SyncAsync();

        Assert.Equal(ProfileSyncOutcome.DownloadedNew, Assert.Single(report.Results).Outcome);
        Assert.Equal("From another PC", Assert.Single(repository.List()).Name);
    }

    [Fact]
    public async Task RemoteDeletedAfterLink_IsReportedWithoutTouchingLocal()
    {
        var server = new FakeServer();
        var sync = CreateService(server, out var repository);
        repository.Save(NewLocalProfile("Aim config", DateTimeOffset.UtcNow));
        await sync.SyncAsync();
        server.Remove(server.OnlyId);

        var report = await sync.SyncAsync();

        Assert.Equal(ProfileSyncOutcome.RemoteDeleted, Assert.Single(report.Results).Outcome);
        Assert.Single(repository.List());
    }
}

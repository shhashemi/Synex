using System.Net;
using System.Net.Http.Json;
using Synex.Core.Online;
using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Synex.Shared.GameDefinitions;
using Synex.Shared.Profiles;
using Xunit;

namespace Synex.Tests.Profiles;

public sealed class ProfileShareServiceTests : IDisposable
{
    private const string Text =
        "\"config\"\n{\n\t\"convars\"\n\t{\n\t\t\"name\"\t\t\"PlayerOne\"\n\t\t\"sensitivity\"\t\t\"1.5\"\n\t}\n}\n";

    private static readonly GameDefinition Definition = new()
    {
        DefinitionVersion = 1,
        GameId = "cs2",
        DisplayName = "CS2",
        AccountSource = new AccountSourceDefinition { Kind = KnownRootKind.SteamUserData },
        Files =
        [
            new GameFileDefinition
            {
                DocumentKind = "cs2.user_convars",
                StorageType = SettingsStorageType.KeyValues,
                AllowedRoot = KnownRootKind.SteamUserData,
                RelativePath = "730/local/cfg/cs2_user_convars_0_slot0.vcfg",
                PrivateSettings = ["config.convars.name"],
            },
        ],
    };

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "synex-share-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeServer _server = new();
    private readonly ProfileRepository _repository;
    private readonly ProfileSyncService _sync;
    private readonly ProfileShareService _shares;

    public ProfileShareServiceTests()
    {
        var fileSystem = new PhysicalFileSystem();
        _repository = new ProfileRepository(_directory, fileSystem);
        var links = new SyncLinkStore(Path.Combine(_directory, "sync-links.json"), fileSystem);
        var http = new HttpClient(_server) { BaseAddress = new Uri("https://server.test/") };
        var api = new SynexApiClient(http, new MemoryTokenStore());
        _sync = new ProfileSyncService(_repository, api, links);
        _shares = new ProfileShareService(_repository, _sync, api, links);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static GameProfile NewProfile() =>
        GameProfile.Create(
            Guid.NewGuid().ToString(),
            "cs2",
            "Aim",
            DateTimeOffset.UtcNow.AddMinutes(-10),
            [new ProfileDocument(new DocumentKind("cs2.user_convars"), Text)]);

    [Fact]
    public async Task Create_UploadsWithoutPrivateSettings()
    {
        var profile = NewProfile();
        _repository.Save(profile);

        var result = await _shares.CreateAsync(Definition, profile);

        Assert.True(result.IsSuccess);
        var uploaded = Assert.Single(_server.Records).Value;
        Assert.DoesNotContain("PlayerOne", uploaded);
        Assert.Contains("sensitivity", uploaded);
        Assert.DoesNotContain("PlayerOne", Assert.Single(_repository.List()).Documents[0].RawText);
    }

    [Fact]
    public async Task Import_SavesACleanCopyUnderANewId()
    {
        var original = NewProfile();
        _repository.Save(original);
        _server.SharedContent = ProfileStorage.Serialize(original);

        var result = await _shares.ImportAsync("123456", [Definition]);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(original.Id, result.Value!.Id);
        Assert.DoesNotContain("PlayerOne", result.Value.Documents[0].RawText);
        Assert.Equal(2, _repository.List().Count);

        // The imported copy is already linked, so a sync does not download it again.
        var report = await _sync.SyncAsync();
        Assert.Contains(report.Results, r => r.LocalId == result.Value.Id && r.Outcome == ProfileSyncOutcome.Unchanged);
        Assert.DoesNotContain(report.Results, r => r.Outcome == ProfileSyncOutcome.DownloadedNew);
    }

    [Fact]
    public async Task Import_OverThePlanLimit_SavesNothing()
    {
        _server.RedeemStatus = HttpStatusCode.Forbidden;

        var result = await _shares.ImportAsync("123456", [Definition]);

        Assert.Equal(ApiError.InvalidRequest, result.Error);
        Assert.Empty(_repository.List());
    }

    [Fact]
    public async Task List_ForAProfileNeverUploaded_IsEmpty()
    {
        var result = await _shares.ListAsync(Guid.NewGuid().ToString());

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    private sealed class MemoryTokenStore : ITokenStore
    {
        public Task<AuthTokens?> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<AuthTokens?>(new AuthTokens("access", "refresh"));

        public Task SaveAsync(AuthTokens tokens, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ClearAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    /// <summary>The few server routes sharing needs; <see cref="Records"/> maps server id to content.</summary>
    private sealed class FakeServer : HttpMessageHandler
    {
        private readonly DateTimeOffset _now = DateTimeOffset.UtcNow;

        public Dictionary<Guid, string> Records { get; } = [];

        public string SharedContent { get; set; } = string.Empty;

        public HttpStatusCode RedeemStatus { get; set; } = HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;

            if (path == "/api/share/redeem")
            {
                if (RedeemStatus != HttpStatusCode.OK)
                {
                    return new HttpResponseMessage(RedeemStatus);
                }

                var id = Guid.NewGuid();
                Records[id] = SharedContent;
                return Json(Summary(id));
            }

            if (path == "/api/share")
            {
                var body = await request.Content!.ReadFromJsonAsync<ShareCodeCreateRequest>(cancellationToken);
                return Json(new ShareCodeSummary(Guid.NewGuid(), "123456", body!.ProfileId, _now, _now.AddDays(30), 0));
            }

            if (path == "/api/profiles" && request.Method == HttpMethod.Get)
            {
                return Json(Records.Keys.Select(Summary).ToList());
            }

            if (request.Method == HttpMethod.Get)
            {
                var id = Guid.Parse(path["/api/profiles/".Length..]);
                return Json(new ProfileDetail(id, "cs2", "Aim", Records[id], _now, _now));
            }

            var upload = await request.Content!.ReadFromJsonAsync<ProfileUploadRequest>(cancellationToken);
            var target = request.Method == HttpMethod.Post ? Guid.NewGuid() : Guid.Parse(path["/api/profiles/".Length..]);
            Records[target] = upload!.Content!;
            return Json(Summary(target));
        }

        private ProfileSummary Summary(Guid id) => new(id, "cs2", "Aim", _now, _now);

        private static HttpResponseMessage Json<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
    }
}

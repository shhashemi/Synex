using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Synex.Core.GameDefinitions;
using Synex.Core.Online;
using Synex.Core.Settings.Apply;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.GameDefinitions;

public sealed class DefinitionUpdaterTests : IDisposable
{
    private readonly string _cache = Path.Combine(Path.GetTempPath(), "synex-definition-tests-" + Guid.NewGuid().ToString("N"));
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly string _json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Definitions", "cs2.json"));

    public void Dispose()
    {
        _key.Dispose();
        if (Directory.Exists(_cache))
        {
            Directory.Delete(_cache, recursive: true);
        }
    }

    private IReadOnlyList<GameDefinition> Bundled => [GameDefinitionLoader.LoadAndValidate(_json)];

    private DefinitionUpdater Updater(string? publicKey = null) =>
        new(_cache, new PhysicalFileSystem(), publicKey ?? _key.ExportSubjectPublicKeyInfoPem());

    private SignedDefinition Signed(int versionStep, ECDsa? key = null)
    {
        var node = JsonNode.Parse(_json)!;
        node["definitionVersion"] = Bundled[0].DefinitionVersion + versionStep;
        return DefinitionSignature.Sign(node.ToJsonString(), key ?? _key);
    }

    private static SynexApiClient Api(SignedDefinition signed) =>
        new(new HttpClient(new FakeServer(signed)) { BaseAddress = new Uri("https://server.test/") }, new NoTokens());

    [Fact]
    public async Task NewerSignedDefinition_IsDownloadedAndUsed()
    {
        var saved = await Updater().UpdateAsync(Bundled, Api(Signed(1)));

        Assert.Equal(1, saved);
        Assert.Equal(Bundled[0].DefinitionVersion + 1, Assert.Single(Updater().Resolve(Bundled)).DefinitionVersion);
    }

    [Fact]
    public async Task DefinitionSignedByAnotherKey_IsRefused()
    {
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var saved = await Updater().UpdateAsync(Bundled, Api(Signed(1, other)));

        Assert.Equal(0, saved);
        Assert.False(Directory.Exists(_cache));
    }

    [Fact]
    public async Task OlderDefinition_NeverReplacesANewerCachedOne()
    {
        await Updater().UpdateAsync(Bundled, Api(Signed(2)));

        var saved = await Updater().UpdateAsync(Bundled, Api(Signed(1)));

        Assert.Equal(0, saved);
        Assert.Equal(Bundled[0].DefinitionVersion + 2, Updater().Resolve(Bundled)[0].DefinitionVersion);
    }

    [Fact]
    public async Task DamagedCacheOrMissingKey_FallsBackToBundled()
    {
        await Updater().UpdateAsync(Bundled, Api(Signed(1)));
        var bundledVersion = Bundled[0].DefinitionVersion;

        Assert.Equal(bundledVersion, Updater("not a key").Resolve(Bundled)[0].DefinitionVersion);

        File.WriteAllText(Path.Combine(_cache, "cs2.signed.json"), "{ broken");

        Assert.Equal(bundledVersion, Updater().Resolve(Bundled)[0].DefinitionVersion);
    }

    private sealed class NoTokens : ITokenStore
    {
        public Task<AuthTokens?> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<AuthTokens?>(null);

        public Task SaveAsync(AuthTokens tokens, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ClearAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeServer(SignedDefinition signed) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = request.RequestUri!.AbsolutePath == "/api/definitions"
                ? JsonContent.Create(new[] { new DefinitionVersionInfo(signed.GameId, signed.DefinitionVersion) })
                : JsonContent.Create(signed);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}

using System.Security.Cryptography;
using Microsoft.Extensions.Logging.Abstractions;
using Synex.Core.GameDefinitions;
using Synex.Server.Definitions;
using Xunit;

namespace Synex.Tests.Server;

public sealed class DefinitionSigningTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("synex-sign").FullName;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public void Dispose()
    {
        _key.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private static string Definition =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Definitions", "cs2.json"));

    [Fact]
    public void Verify_AcceptsAGenuineDefinition()
    {
        var signed = DefinitionSignature.Sign(Definition, _key);

        Assert.Equal("cs2", DefinitionSignature.Verify(signed, _key)?.GameId);
    }

    [Fact]
    public void Verify_RejectsChangesAndOtherKeys()
    {
        var signed = DefinitionSignature.Sign(Definition, _key);
        var changed = Convert.FromBase64String(signed.Payload);
        changed[^1] ^= 1;
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        Assert.Null(DefinitionSignature.Verify(signed with { Payload = Convert.ToBase64String(changed) }, _key));
        Assert.Null(DefinitionSignature.Verify(signed with { DefinitionVersion = 99 }, _key));
        Assert.Null(DefinitionSignature.Verify(signed with { Signature = "not base64" }, _key));
        Assert.Null(DefinitionSignature.Verify(signed, other));
    }

    [Fact]
    public void Cli_PublishesWhatTheStoreServes()
    {
        var privatePath = Path.Combine(_folder, "key.private.pem");
        var publicPath = Path.Combine(_folder, "key.public.pem");
        var published = Path.Combine(_folder, "out");
        var input = Path.Combine(AppContext.BaseDirectory, "Definitions");

        Assert.Equal(0, DefinitionsCli.Run(["keygen", privatePath, publicPath], TextWriter.Null));
        Assert.Equal(1, DefinitionsCli.Run(["keygen", privatePath, publicPath], TextWriter.Null));
        Assert.Equal(0, DefinitionsCli.Run(["sign", privatePath, input, published], TextWriter.Null));
        File.WriteAllText(Path.Combine(published, "junk" + DefinitionStore.FileSuffix), "not json");

        var listed = new DefinitionStore(published, NullLogger<DefinitionStore>.Instance).List();

        Assert.Equal(new[] { "cs2", "r6" }, listed.Select(d => d.GameId).ToArray());
        using var publicKey = ECDsa.Create();
        publicKey.ImportFromPem(File.ReadAllText(publicPath));
        Assert.All(listed, d => Assert.NotNull(DefinitionSignature.Verify(d, publicKey)));
    }
}

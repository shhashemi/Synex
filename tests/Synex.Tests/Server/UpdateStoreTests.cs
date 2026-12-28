using Microsoft.Extensions.Configuration;
using Synex.Server.Updates;
using Synex.Shared.Updates;
using Xunit;

namespace Synex.Tests.Server;

public sealed class UpdateStoreTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("synex-updates-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private UpdateStore Create(string? minimumVersion = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Updates:MinimumVersion", minimumVersion)])
            .Build();
        return new UpdateStore(configuration, _root);
    }

    private void Write(string relativePath)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
    }

    [Theory]
    [InlineData("releases.win.json", "application/json", true)]
    [InlineData("RELEASES", "text/plain", true)]
    [InlineData("Synex-1.0.0-full.nupkg", "application/octet-stream", false)]
    [InlineData("Synex-win-Setup.exe", "application/octet-stream", false)]
    public void Find_ServesReleaseFiles(string name, string contentType, bool isFeed)
    {
        Write(Path.Combine("updates", name));

        var file = Create().Find(name);

        Assert.NotNull(file);
        Assert.Equal(contentType, file.ContentType);
        Assert.Equal(isFeed, file.IsFeed);
    }

    [Theory]
    [InlineData("../secret.exe")]
    [InlineData("..\\secret.exe")]
    [InlineData(".hidden.exe")]
    [InlineData("appsettings.json")]
    [InlineData("notes.txt")]
    [InlineData("missing.nupkg")]
    public void Find_RejectsEverythingElse(string name)
    {
        Write("secret.exe");
        Write(Path.Combine("updates", ".hidden.exe"));
        Write(Path.Combine("updates", "appsettings.json"));
        Write(Path.Combine("updates", "notes.txt"));

        Assert.Null(Create().Find(name));
    }

    [Theory]
    [InlineData(null, "0.0.0")]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("1.2.3-beta.1", "1.2.3")]
    [InlineData("1.2", null)]
    [InlineData("latest", null)]
    public void GetVersionPolicy_NormalizesOrRejects(string? configured, string? expected)
    {
        ClientVersionPolicy? policy = Create(configured).GetVersionPolicy();

        Assert.Equal(expected, policy?.MinimumVersion);
    }
}

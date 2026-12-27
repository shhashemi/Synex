using Synex.Core.Detection;
using Synex.Core.Profiles;
using Synex.Core.Settings.Apply;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Profiles;

public sealed class ProfileSnapshotTests : IDisposable
{
    private const string AccountId = "123456789";

    private readonly string _directory = Directory.CreateTempSubdirectory("synex-profiles-").FullName;

    [Fact]
    public void Capture_RemovesPrivateAndIdentifyingSettings()
    {
        var files = new InMemoryFileSystem();
        files.Seed("root/a.vcfg", """
            "config"
            {
                "convars"
                {
                    "name$2" "Player"
                    "owner" "123456789"
                    "sensitivity" "1.5"
                }
            }
            """);

        var document = Assert.Single(ProfileSnapshotBuilder.Capture(Definition(), Account(), files));

        Assert.DoesNotContain("Player", document.RawText, StringComparison.Ordinal);
        Assert.DoesNotContain(AccountId, document.RawText, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", document.RawText, StringComparison.Ordinal);
        Assert.Contains("\"sensitivity\" \"1.5\"", document.RawText, StringComparison.Ordinal);
    }

    [Fact]
    public void Repository_SavesListsAndDeletes()
    {
        var repository = new ProfileRepository(_directory, new PhysicalFileSystem());
        var profile = GameProfile.Create(
            Guid.NewGuid().ToString(), "cs2", "اصلی", DateTimeOffset.UnixEpoch, []);

        repository.Save(profile);
        File.WriteAllText(Path.Combine(_directory, "damaged.json"), "{");

        Assert.Equal("اصلی", Assert.Single(repository.List()).Name);

        repository.Delete(profile.Id);

        Assert.Empty(repository.List());
    }

    [Fact]
    public void Repository_IgnoresCopiedFiles()
    {
        var repository = new ProfileRepository(_directory, new PhysicalFileSystem());
        var profile = GameProfile.Create(
            Guid.NewGuid().ToString(), "cs2", "a", DateTimeOffset.UnixEpoch, []);
        repository.Save(profile);
        File.Copy(
            Path.Combine(_directory, profile.Id + ".json"),
            Path.Combine(_directory, "copy.json"));

        Assert.Single(repository.List());
    }

    [Fact]
    public void Repository_RejectsNonGuidIds()
    {
        var repository = new ProfileRepository(_directory, new PhysicalFileSystem());

        Assert.Throws<ArgumentException>(() => repository.Delete("../settings"));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static GameAccount Account() => new(KnownRootKind.SteamUserData, AccountId, "root");

    private static GameDefinition Definition() => new()
    {
        DefinitionVersion = 1,
        GameId = "cs2",
        DisplayName = "CS2",
        AccountSource = new AccountSourceDefinition { Kind = KnownRootKind.SteamUserData },
        Files =
        [
            new GameFileDefinition
            {
                DocumentKind = "cs2.a",
                StorageType = SettingsStorageType.KeyValues,
                AllowedRoot = KnownRootKind.SteamUserData,
                RelativePath = "a.vcfg",
                PrivateSettings = ["config.convars.name"],
            },
        ],
    };
}

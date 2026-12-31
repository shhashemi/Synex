using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Profiles;

public sealed class ProfileEntriesTests
{
    [Fact]
    public void Read_SkipsPrivateSettings_AndSelectsOnlyPortableKnownOnes()
    {
        var kind = new DocumentKind("r6.a");
        SettingId Id(string key) => SettingId.Create(kind, new SettingPath("S", key));
        var catalog = SettingsCatalog.Create(
        [
            new CatalogEntry(Id("Sens"), "حساسیت", SettingCategory.Mouse),
            new CatalogEntry(Id("Width"), "عرض", SettingCategory.Video, isMachineSpecific: true),
        ]);
        var profile = GameProfile.Create(
            "p", "r6", "n", DateTimeOffset.UnixEpoch,
            [new ProfileDocument(kind, "[S]\nSens=1\nWidth=2\nDevice=x\nExtra=3\n")]);

        var entries = ProfileEntries.Read(Definition(), profile, catalog);
        var selection = ProfileEntries.DefaultSelection(entries);

        Assert.Equal(new[] { "S.Sens", "S.Width", "S.Extra" }, entries.Select(e => e.Entry.Path.ToString()));
        Assert.Equal(1, selection.Count);
        Assert.True(selection.IsSelected(Id("Sens")));
    }

    private static GameDefinition Definition() => new()
    {
        DefinitionVersion = 1,
        GameId = "r6",
        DisplayName = "R6",
        AccountSource = new AccountSourceDefinition { Kind = KnownRootKind.UbisoftR6Documents },
        Files =
        [
            new GameFileDefinition
            {
                DocumentKind = "r6.a",
                StorageType = SettingsStorageType.Ini,
                AllowedRoot = KnownRootKind.UbisoftR6Documents,
                RelativePath = "a.ini",
                PrivateSettings = ["S.Device"],
            },
        ],
    };
}

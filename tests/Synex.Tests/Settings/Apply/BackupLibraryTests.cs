using Synex.Core.Detection;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Settings.Apply;

public sealed class BackupLibraryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("synex-backups-").FullName;
    private readonly PhysicalFileSystem _files = new();

    [Fact]
    public void Restore_WritesTheOldContent_AndKeepsTheCurrentOne()
    {
        var settings = Seed("new");
        SaveBackup("20260101_000000_000", settings, "old");
        var library = Library();

        var backup = Assert.Single(library.List([Definition()]));
        var report = library.Restore(backup);

        Assert.Equal(RestoreOutcomeKind.Restored, report.Kind);
        Assert.Equal("old", File.ReadAllText(settings));
        var safety = library.List([Definition()]).First();
        Assert.Equal("new", File.ReadAllText(safety.Manifest.Entries[0].BackupPath!));
    }

    [Fact]
    public void List_IgnoresManifestsPointingOutsideTheAccount()
    {
        Seed("new");
        SaveBackup("20260101_000000_000", Path.Combine(_root, "elsewhere.txt"), "old");

        Assert.Empty(Library().List([Definition()]));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Seed(string content)
    {
        var account = Directory.CreateDirectory(Path.Combine(_root, "account")).FullName;
        var path = _files.CombinePath(account, "a.ini");
        File.WriteAllText(path, content);
        return path;
    }

    private void SaveBackup(string id, string originalPath, string content)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "backups", "r6", id)).FullName;
        var copy = _files.CombinePath(folder, "r6.a.bak");
        File.WriteAllText(copy, content);
        BackupManifestStorage.Save(
            new BackupManifest(id, folder, [new BackupManifestEntry(new DocumentKind("r6.a"), originalPath, copy)]),
            _files);
    }

    private BackupLibrary Library() => new(
        Path.Combine(_root, "backups"),
        _files,
        new NoProcesses(),
        new OneAccount(new GameAccount(KnownRootKind.UbisoftR6Documents, "id", Path.Combine(_root, "account"))),
        new FixedClock(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero)));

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
            },
        ],
    };

    private sealed class NoProcesses : IRunningProcessChecker
    {
        public IReadOnlyList<LauncherProcess> FindRunning(IEnumerable<LauncherProcess> processes) => [];
    }

    private sealed class OneAccount(GameAccount account) : IAccountDiscovery
    {
        public IReadOnlyList<GameAccount> Discover(KnownRootKind kind) => [account];
    }
}

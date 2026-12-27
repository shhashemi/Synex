using Synex.Core.Detection;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Selection;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Settings.Apply;

public sealed class ApplyFlowTests
{
    private const string Original = "[S]\nA=1\nB=2\n";

    private readonly InMemoryFileSystem _files = new();
    private readonly FakeProcesses _processes = new();

    public ApplyFlowTests() => _files.Seed("root/a.ini", Original);

    [Fact]
    public void Run_WhileGameRuns_WritesNothing()
    {
        _processes.Running = true;

        var report = Run("A", "9");

        Assert.Equal(ApplyOutcomeKind.Blocked, report.Kind);
        Assert.Equal(Original, _files.ReadAllText("root/a.ini"));
    }

    [Fact]
    public void Run_BacksUpRecordsAndWritesOnlySelectedSettings()
    {
        var report = Run("A", "9");

        Assert.Equal(ApplyOutcomeKind.Applied, report.Kind);
        Assert.Equal("[S]\nA=9\nB=2\n", _files.ReadAllText("root/a.ini"));
        var manifest = BackupManifestStorage.Load(report.Execution!.Manifest.BackupDirectory, _files);
        Assert.Equal(Original, _files.ReadAllText(Assert.Single(manifest.Entries).BackupPath!));
    }

    [Fact]
    public void Run_WhenValuesMatch_ReportsNoChanges() =>
        Assert.Equal(ApplyOutcomeKind.NoChanges, Run("A", "1").Kind);

    private ApplyReport Run(string key, string value)
    {
        var entry = new ClassifiedSettingEntry(
            new SettingEntry(new DocumentKind("r6.a"), new SettingPath("S", key), value), null);
        var flow = new ApplyFlow(_files, _processes, new FixedClock(DateTimeOffset.UnixEpoch));

        return flow.Run(
            Definition(),
            new GameAccount(KnownRootKind.UbisoftR6Documents, "id", "root"),
            [entry],
            SettingsSelection.Of([entry.Entry.Id]),
            "backups");
    }

    private static GameDefinition Definition() => new()
    {
        DefinitionVersion = 1,
        GameId = "r6",
        DisplayName = "R6",
        LaunchersToClose = [new LauncherProcess { ProcessName = "game.exe" }],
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

    private sealed class FakeProcesses : IRunningProcessChecker
    {
        public bool Running { get; set; }

        public IReadOnlyList<LauncherProcess> FindRunning(IEnumerable<LauncherProcess> processes) =>
            Running ? processes.ToList() : [];
    }
}

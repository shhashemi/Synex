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

    [Fact]
    public void RunMany_BacksUpAndRestoresEachAccountSeparately()
    {
        _files.Seed("other/a.ini", "[S]\nA=5\nB=6\n");

        var results = RunMany("root", "other");

        Assert.All(results, r => Assert.Equal(ApplyOutcomeKind.Applied, r.Report!.Kind));
        var first = results[0].Report!.Execution!.Manifest;
        var second = results[1].Report!.Execution!.Manifest;
        Assert.NotEqual(first.BackupDirectory, second.BackupDirectory);

        new ApplyExecutor(_files, new FixedClock(DateTimeOffset.UnixEpoch)).Restore(second);

        Assert.Equal("[S]\nA=5\nB=6\n", _files.ReadAllText("other/a.ini"));
        Assert.Equal("[S]\nA=9\nB=2\n", _files.ReadAllText("root/a.ini"));
    }

    [Fact]
    public void RunMany_TargetWithoutFiles_IsReportedAndNothingIsCreated()
    {
        var results = RunMany("empty", "root");

        Assert.Equal(ApplyOutcomeKind.TargetNotReady, results[0].Report!.Kind);
        Assert.Equal(new DocumentKind("r6.a"), Assert.Single(results[0].Report!.MissingFiles!));
        Assert.False(_files.FileExists("empty/a.ini"));
        Assert.Equal(ApplyOutcomeKind.Applied, results[1].Report!.Kind);
    }

    [Fact]
    public void RunMany_OneAccountFailing_DoesNotStopTheOthers()
    {
        _files.FailReadOf = "broken/a.ini";
        _files.Seed("broken/a.ini", Original);

        var results = RunMany("broken", "root");

        Assert.Null(results[0].Report);
        Assert.Equal(nameof(IOException), results[0].ErrorType);
        Assert.Equal(ApplyOutcomeKind.Applied, results[1].Report!.Kind);
    }

    [Fact]
    public void Run_NeverWritesPrivateSettings()
    {
        var definition = Definition();
        definition.Files[0].PrivateSettings = ["S.A"];

        Assert.Equal(ApplyOutcomeKind.NoChanges, Run("A", "9", definition).Kind);
        Assert.Equal(Original, _files.ReadAllText("root/a.ini"));
    }

    private IReadOnlyList<AccountApplyResult> RunMany(params string[] roots)
    {
        var entry = Entry("A", "9");

        return Flow().RunMany(
            Definition(),
            roots.Select(Account).ToList(),
            [entry],
            SettingsSelection.Of([entry.Entry.Id]),
            "backups");
    }

    private ApplyFlow Flow() => new(_files, _processes, new FixedClock(DateTimeOffset.UnixEpoch));

    private static GameAccount Account(string root) => new(KnownRootKind.UbisoftR6Documents, root, root);

    private static ClassifiedSettingEntry Entry(string key, string value) =>
        new(new SettingEntry(new DocumentKind("r6.a"), new SettingPath("S", key), value), null);

    private ApplyReport Run(string key, string value, GameDefinition? definition = null)
    {
        var entry = Entry(key, value);

        return Flow().Run(
            definition ?? Definition(),
            Account("root"),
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

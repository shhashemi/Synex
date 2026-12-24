using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Xunit;

namespace Synex.Tests.Settings.Apply;

public class ApplyExecutorTests
{
    private static readonly DocumentKind VideoKind = new("cs2.video");
    private static readonly DocumentKind AudioKind = new("r6.game_settings");

    private static FileChangePlan ModifiedPlan(DocumentKind kind, string originalText, string newText) =>
        new(kind, originalText, newText, FilePlanStatus.Modified, []);

    private static FileChangePlan UnchangedPlan(DocumentKind kind, string text) =>
        new(kind, text, text, FilePlanStatus.Unchanged, []);

    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, 678, TimeSpan.Zero));

    [Fact]
    public void Execute_Backs_Up_Writes_And_Verifies_A_Modified_File()
    {
        var fileSystem = new InMemoryFileSystem();
        fileSystem.Seed("/game/video.txt", "old content");

        var plan = new ApplyPlan([ModifiedPlan(VideoKind, "old content", "new content")]);
        var paths = new Dictionary<DocumentKind, string> { [VideoKind] = "/game/video.txt" };

        var executor = new ApplyExecutor(fileSystem, Clock);
        var result = executor.Execute(plan, paths, "/backups");

        Assert.True(result.AllSucceeded);
        var outcome = Assert.Single(result.Outcomes);
        Assert.Equal(FileApplyStatus.Applied, outcome.Status);
        Assert.Equal("new content", fileSystem.ReadAllText("/game/video.txt"));

        Assert.NotNull(outcome.BackupPath);
        Assert.Equal("old content", fileSystem.ReadAllText(outcome.BackupPath!));
        Assert.Equal("20260102_030405_678", result.Manifest.BackupId);
    }

    [Fact]
    public void Execute_Skips_Backup_When_File_Did_Not_Exist_Before()
    {
        var fileSystem = new InMemoryFileSystem();
        // No Seed call: the file does not exist yet.

        var plan = new ApplyPlan([ModifiedPlan(VideoKind, "", "brand new content")]);
        var paths = new Dictionary<DocumentKind, string> { [VideoKind] = "/game/video.txt" };

        var executor = new ApplyExecutor(fileSystem, Clock);
        var result = executor.Execute(plan, paths, "/backups");

        var outcome = Assert.Single(result.Outcomes);
        Assert.Equal(FileApplyStatus.Applied, outcome.Status);
        Assert.Null(outcome.BackupPath);
        Assert.Equal("brand new content", fileSystem.ReadAllText("/game/video.txt"));
    }

    [Fact]
    public void Execute_Only_Touches_Modified_Files_Not_Unchanged_Ones()
    {
        var fileSystem = new InMemoryFileSystem();
        fileSystem.Seed("/game/video.txt", "same");
        fileSystem.Seed("/game/audio.ini", "same");

        var plan = new ApplyPlan(
        [
            UnchangedPlan(VideoKind, "same"),
            ModifiedPlan(AudioKind, "same", "changed"),
        ]);
        var paths = new Dictionary<DocumentKind, string>
        {
            [VideoKind] = "/game/video.txt",
            [AudioKind] = "/game/audio.ini",
        };

        var executor = new ApplyExecutor(fileSystem, Clock);
        var result = executor.Execute(plan, paths, "/backups");

        // Only the modified file produces an outcome / gets backed up.
        var outcome = Assert.Single(result.Outcomes);
        Assert.Equal(AudioKind, outcome.Kind);
        Assert.Equal("same", fileSystem.ReadAllText("/game/video.txt"));
        Assert.Equal("changed", fileSystem.ReadAllText("/game/audio.ini"));
    }

    [Fact]
    public void Execute_Throws_When_A_Modified_File_Has_No_Path()
    {
        var fileSystem = new InMemoryFileSystem();
        var plan = new ApplyPlan([ModifiedPlan(VideoKind, "old", "new")]);

        var executor = new ApplyExecutor(fileSystem, Clock);

        Assert.Throws<ArgumentException>(() => executor.Execute(plan, new Dictionary<DocumentKind, string>(), "/backups"));
    }

    [Fact]
    public void Execute_Reports_Failure_And_Keeps_Original_When_The_Move_Fails()
    {
        var fileSystem = new InMemoryFileSystem { FailMoveToDestination = path => path == "/game/video.txt" };
        fileSystem.Seed("/game/video.txt", "old content");

        var plan = new ApplyPlan([ModifiedPlan(VideoKind, "old content", "new content")]);
        var paths = new Dictionary<DocumentKind, string> { [VideoKind] = "/game/video.txt" };

        var executor = new ApplyExecutor(fileSystem, Clock);
        var result = executor.Execute(plan, paths, "/backups");

        Assert.False(result.AllSucceeded);
        var outcome = Assert.Single(result.Outcomes);
        Assert.Equal(FileApplyStatus.Failed, outcome.Status);
        Assert.NotNull(outcome.ErrorMessage);
        // The failed move never replaced the original.
        Assert.Equal("old content", fileSystem.ReadAllText("/game/video.txt"));
    }

    [Fact]
    public void Execute_Auto_Restores_From_Backup_When_Verification_Fails()
    {
        var hasTamperedOnce = false;
        var fileSystem = new InMemoryFileSystem
        {
            // Simulate something corrupting the file right after our write
            // lands, but only once — otherwise the auto-restore's own Move
            // would get "corrupted" the same way, and this test could never
            // observe a successful restore.
            TamperAfterMove = (path, content) =>
            {
                if (path != "/game/video.txt" || hasTamperedOnce)
                {
                    return content;
                }

                hasTamperedOnce = true;
                return "corrupted!";
            },
        };
        fileSystem.Seed("/game/video.txt", "old content");

        var plan = new ApplyPlan([ModifiedPlan(VideoKind, "old content", "new content")]);
        var paths = new Dictionary<DocumentKind, string> { [VideoKind] = "/game/video.txt" };

        var executor = new ApplyExecutor(fileSystem, Clock);
        var result = executor.Execute(plan, paths, "/backups");

        var outcome = Assert.Single(result.Outcomes);
        Assert.Equal(FileApplyStatus.Failed, outcome.Status);
        Assert.Contains("restored from its backup", outcome.ErrorMessage);
        // Restored to the pre-apply content, not left corrupted or half-applied.
        Assert.Equal("old content", fileSystem.ReadAllText("/game/video.txt"));
    }

    [Fact]
    public void Restore_Writes_Back_Backed_Up_Content()
    {
        var fileSystem = new InMemoryFileSystem();
        fileSystem.Seed("/game/video.txt", "old content");

        var plan = new ApplyPlan([ModifiedPlan(VideoKind, "old content", "new content")]);
        var paths = new Dictionary<DocumentKind, string> { [VideoKind] = "/game/video.txt" };

        var executor = new ApplyExecutor(fileSystem, Clock);
        var applyResult = executor.Execute(plan, paths, "/backups");
        Assert.True(applyResult.AllSucceeded);
        Assert.Equal("new content", fileSystem.ReadAllText("/game/video.txt"));

        var restoreResult = executor.Restore(applyResult.Manifest);

        Assert.True(restoreResult.AllSucceeded);
        Assert.Equal("old content", fileSystem.ReadAllText("/game/video.txt"));
    }

    [Fact]
    public void Restore_Deletes_A_File_That_Did_Not_Exist_Before_Apply()
    {
        var fileSystem = new InMemoryFileSystem();

        var plan = new ApplyPlan([ModifiedPlan(VideoKind, "", "brand new content")]);
        var paths = new Dictionary<DocumentKind, string> { [VideoKind] = "/game/video.txt" };

        var executor = new ApplyExecutor(fileSystem, Clock);
        var applyResult = executor.Execute(plan, paths, "/backups");
        Assert.True(fileSystem.FileExists("/game/video.txt"));

        var restoreResult = executor.Restore(applyResult.Manifest);

        Assert.True(restoreResult.AllSucceeded);
        Assert.False(fileSystem.FileExists("/game/video.txt"));
    }
}

using Synex.Core.Detection;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Ini;
using Synex.Core.Settings.KeyValues;
using Synex.Core.Settings.Selection;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Settings.Apply;

public enum ApplyStage
{
    CheckingProcesses,
    ReadingFiles,
    Writing,
}

public enum ApplyOutcomeKind
{
    /// <summary>A game or launcher is running; nothing was touched.</summary>
    Blocked,

    /// <summary>The files already match; nothing was touched.</summary>
    NoChanges,

    Applied,

    /// <summary>At least one file failed; see the backup folder.</summary>
    Failed,
}

public sealed record ApplyReport(
    ApplyOutcomeKind Kind,
    IReadOnlyList<LauncherProcess> Running,
    ApplyExecutionResult? Execution = null);

/// <summary>
/// The safe apply sequence: closed-game check, read the target files, plan,
/// check again, then back up, write and verify (<see cref="ApplyExecutor"/>).
/// Processes are only reported, never closed.
/// </summary>
public sealed class ApplyFlow(IFileSystem fileSystem, IRunningProcessChecker processes, IClock clock)
{
    public IReadOnlyList<LauncherProcess> FindRunning(GameDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return processes.FindRunning(definition.LaunchersToClose);
    }

    /// <summary>
    /// Applies the selected profile settings to the account. Only settings
    /// already present in the target are changed. Throws, without writing,
    /// if a target file cannot be read.
    /// </summary>
    public ApplyReport Run(
        GameDefinition definition,
        GameAccount account,
        IReadOnlyList<ClassifiedSettingEntry> profileEntries,
        SettingsSelection selection,
        string backupRootDirectory,
        IProgress<ApplyStage>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(profileEntries);
        ArgumentNullException.ThrowIfNull(selection);

        progress?.Report(ApplyStage.CheckingProcesses);
        var running = FindRunning(definition);
        if (running.Count > 0)
        {
            return new ApplyReport(ApplyOutcomeKind.Blocked, running);
        }

        progress?.Report(ApplyStage.ReadingFiles);
        var documents = new List<EditableSettingsDocument>();
        var paths = new Dictionary<DocumentKind, string>();

        // Definitions are validated on load, so relative paths cannot leave the root.
        foreach (var file in definition.Files.Where(f => f.AllowedRoot == account.Kind))
        {
            var path = fileSystem.CombinePath(account.RootPath, file.RelativePath);
            if (!fileSystem.FileExists(path))
            {
                continue;
            }

            var kind = new DocumentKind(file.DocumentKind);
            var text = fileSystem.ReadAllText(path);
            documents.Add(file.StorageType switch
            {
                SettingsStorageType.Ini => EditableSettingsDocument.FromIni(IniDocument.Parse(kind, text)),
                SettingsStorageType.KeyValues =>
                    EditableSettingsDocument.FromKeyValues(KeyValuesDocument.Parse(kind, text)),
                _ => throw new NotSupportedException($"Unsupported storage type '{file.StorageType}'."),
            });
            paths.Add(kind, path);
        }

        var targetValues = profileEntries
            .Where(e => selection.IsSelected(e.Entry.Id))
            .ToDictionary(e => e.Entry.Id, e => e.Entry.RawValue);

        var plan = ApplyPlanner.Plan(documents, targetValues, selection);
        if (!plan.HasAnyChanges)
        {
            return new ApplyReport(ApplyOutcomeKind.NoChanges, []);
        }

        // The user may have started the game in the meantime.
        running = FindRunning(definition);
        if (running.Count > 0)
        {
            return new ApplyReport(ApplyOutcomeKind.Blocked, running);
        }

        progress?.Report(ApplyStage.Writing);
        var result = new ApplyExecutor(fileSystem, clock).Execute(plan, paths, backupRootDirectory);

        return new ApplyReport(
            result.AllSucceeded ? ApplyOutcomeKind.Applied : ApplyOutcomeKind.Failed, [], result);
    }
}

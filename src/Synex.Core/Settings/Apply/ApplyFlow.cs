using Synex.Core.Detection;
using Synex.Core.Profiles;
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

    /// <summary>The account has none of the files the selection needs; nothing was touched.</summary>
    TargetNotReady,
}

public sealed record ApplyReport(
    ApplyOutcomeKind Kind,
    IReadOnlyList<LauncherProcess> Running,
    ApplyExecutionResult? Execution = null,
    IReadOnlyList<DocumentKind>? MissingFiles = null);

/// <summary>One target of <see cref="ApplyFlow.RunMany"/>.</summary>
/// <param name="Report">Null if the run for this account threw.</param>
/// <param name="ErrorType">The exception type only: messages can contain account ids.</param>
public sealed record AccountApplyResult(GameAccount Account, ApplyReport? Report, string? ErrorType = null);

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
    /// Applies the same selection to each account in turn, with a separate
    /// backup per account. One account failing does not stop the others.
    /// </summary>
    public IReadOnlyList<AccountApplyResult> RunMany(
        GameDefinition definition,
        IReadOnlyList<GameAccount> accounts,
        IReadOnlyList<ClassifiedSettingEntry> profileEntries,
        SettingsSelection selection,
        string backupRootDirectory)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(profileEntries);
        ArgumentNullException.ThrowIfNull(selection);

        var results = new List<AccountApplyResult>();

        foreach (var account in accounts.DistinctBy(a => a.RootPath, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var report = Run(definition, account, profileEntries, selection, backupRootDirectory);
                results.Add(new AccountApplyResult(account, report));
            }
            catch (Exception ex)
            {
                results.Add(new AccountApplyResult(account, null, ex.GetType().Name));
            }
        }

        return results;
    }

    /// <summary>
    /// Applies the selected profile settings to the account. Only settings
    /// already present in the target are changed, private settings are never
    /// written, and missing files are reported rather than created. Throws,
    /// without writing, if a target file cannot be read.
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
        // Private settings belong to their account and never move to another.
        var applicable = profileEntries
            .Where(e => selection.IsSelected(e.Entry.Id) && !IsPrivate(definition, e.Entry))
            .ToList();
        var needed = applicable.Select(e => e.Entry.DocumentKind).ToHashSet();
        var missing = new List<DocumentKind>();
        var documents = new List<EditableSettingsDocument>();
        var paths = new Dictionary<DocumentKind, string>();

        // Definitions are validated on load, so relative paths cannot leave the root.
        foreach (var file in definition.Files.Where(f => f.AllowedRoot == account.Kind))
        {
            var path = fileSystem.CombinePath(account.RootPath, file.RelativePath);
            var kind = new DocumentKind(file.DocumentKind);
            if (!fileSystem.FileExists(path))
            {
                // Not created: a file holding only some settings may confuse the game.
                if (needed.Contains(kind))
                {
                    missing.Add(kind);
                }

                continue;
            }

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

        if (needed.Count > 0 && !paths.Keys.Any(needed.Contains))
        {
            return new ApplyReport(ApplyOutcomeKind.TargetNotReady, [], MissingFiles: missing);
        }

        var targetValues = applicable
            .ToDictionary(e => e.Entry.Id, e => e.Entry.RawValue);

        var plan = ApplyPlanner.Plan(documents, targetValues, selection);
        if (!plan.HasAnyChanges)
        {
            return new ApplyReport(ApplyOutcomeKind.NoChanges, [], MissingFiles: missing);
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
            result.AllSucceeded ? ApplyOutcomeKind.Applied : ApplyOutcomeKind.Failed, [], result, missing);
    }

    private static bool IsPrivate(GameDefinition definition, SettingEntry entry) =>
        definition.Files.Any(f => f.DocumentKind == entry.DocumentKind.Value
            && PrivateSettingRules.IsPrivate(entry.Path, f.PrivateSettings));
}

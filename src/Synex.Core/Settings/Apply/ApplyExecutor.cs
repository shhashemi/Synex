using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace Synex.Core.Settings.Apply;

public enum FileApplyStatus
{
    Applied,
    Failed,
}

public enum FileRestoreStatus
{
    Restored,
    Failed,
}

/// <summary>The outcome of applying one file from an <see cref="ApplyPlan"/>.</summary>
public sealed class FileApplyOutcome(
    DocumentKind kind,
    string originalPath,
    string? backupPath,
    FileApplyStatus status,
    string? errorMessage = null)
{
    public DocumentKind Kind { get; } = kind;

    public string OriginalPath { get; } = originalPath;

    public string? BackupPath { get; } = backupPath;

    public FileApplyStatus Status { get; } = status;

    public string? ErrorMessage { get; } = errorMessage;
}

/// <summary>The result of one <see cref="ApplyExecutor.Execute"/> run: the backup it made, plus a per-file outcome.</summary>
public sealed class ApplyExecutionResult(BackupManifest manifest, ImmutableArray<FileApplyOutcome> outcomes)
{
    public BackupManifest Manifest { get; } = manifest;

    public ImmutableArray<FileApplyOutcome> Outcomes { get; } = outcomes;

    public bool AllSucceeded => Outcomes.All(outcome => outcome.Status == FileApplyStatus.Applied);
}

/// <summary>The outcome of restoring one file from a backup.</summary>
public sealed class FileRestoreOutcome(DocumentKind kind, string originalPath, FileRestoreStatus status, string? errorMessage = null)
{
    public DocumentKind Kind { get; } = kind;

    public string OriginalPath { get; } = originalPath;

    public FileRestoreStatus Status { get; } = status;

    public string? ErrorMessage { get; } = errorMessage;
}

public sealed class RestoreResult(ImmutableArray<FileRestoreOutcome> outcomes)
{
    public ImmutableArray<FileRestoreOutcome> Outcomes { get; } = outcomes;

    public bool AllSucceeded => Outcomes.All(outcome => outcome.Status == FileRestoreStatus.Restored);
}

/// <summary>
/// Carries out a B7 <see cref="ApplyPlan"/> safely: for every
/// modified file, takes a timestamped backup of whatever is there now,
/// writes the new content to a temporary path and atomically moves it
/// into place, then reads it back to verify the write actually took —
/// auto-restoring that one file from its backup if verification fails.
/// Also exposes <see cref="Restore"/> for the one-click restore screen
/// (step E8), using the same atomic-write approach in reverse.
/// </summary>
/// <remarks>
/// Deliberately keeps going after one file fails — files are independent,
/// so one bad write should not block the rest from applying. Whether the
/// game/launcher is actually closed is checked by the apply flow (step
/// E7) before this executor ever runs; this class only deals with the
/// file operations themselves.
/// </remarks>
public sealed class ApplyExecutor(IFileSystem fileSystem, IClock clock)
{
    public ApplyExecutor()
        : this(new PhysicalFileSystem(), new SystemClock())
    {
    }

    public ApplyExecutionResult Execute(ApplyPlan plan, IReadOnlyDictionary<DocumentKind, string> filePaths, string backupRootDirectory)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(filePaths);
        ArgumentException.ThrowIfNullOrWhiteSpace(backupRootDirectory);

        var modifiedFiles = plan.ModifiedFiles.ToImmutableArray();

        var missingPaths = modifiedFiles.Where(file => !filePaths.ContainsKey(file.Kind)).Select(file => file.Kind.ToString()).ToList();

        if (missingPaths.Count > 0)
        {
            throw new ArgumentException($"No file path provided for: {string.Join(", ", missingPaths)}.", nameof(filePaths));
        }

        var timestamp = clock.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
        var backupId = timestamp;
        var backupDirectory = fileSystem.CombinePath(backupRootDirectory, backupId);

        // Several accounts can be applied within one millisecond; never reuse a backup.
        for (var n = 2; fileSystem.FileExists(fileSystem.CombinePath(backupDirectory, BackupManifestStorage.FileName)); n++)
        {
            backupId = $"{timestamp}_{n}";
            backupDirectory = fileSystem.CombinePath(backupRootDirectory, backupId);
        }

        fileSystem.CreateDirectory(backupDirectory);

        var manifestEntries = ImmutableArray.CreateBuilder<BackupManifestEntry>();
        var outcomes = ImmutableArray.CreateBuilder<FileApplyOutcome>();

        foreach (var file in modifiedFiles)
        {
            var originalPath = filePaths[file.Kind];
            string? backupPath;

            try
            {
                backupPath = BackUpIfPresent(file.Kind, originalPath, backupDirectory);
                manifestEntries.Add(new BackupManifestEntry(file.Kind, originalPath, backupPath));

                // Saved before writing, so an interrupted apply can still be restored.
                BackupManifestStorage.Save(
                    new BackupManifest(backupId, backupDirectory, manifestEntries.ToImmutable()), fileSystem);
            }
            catch (Exception ex)
            {
                // No backup, no write.
                outcomes.Add(new FileApplyOutcome(
                    file.Kind, originalPath, null, FileApplyStatus.Failed, $"Backup failed: {ex.GetType().Name}"));
                continue;
            }

            outcomes.Add(ApplyOneFile(file, originalPath, backupPath));
        }

        var manifest = new BackupManifest(backupId, backupDirectory, manifestEntries.ToImmutable());
        return new ApplyExecutionResult(manifest, outcomes.ToImmutable());
    }

    private string? BackUpIfPresent(DocumentKind kind, string originalPath, string backupDirectory)
    {
        if (!fileSystem.FileExists(originalPath))
        {
            return null;
        }

        var backupPath = fileSystem.CombinePath(backupDirectory, SafeFileName(kind) + ".bak");
        fileSystem.Copy(originalPath, backupPath);
        return backupPath;
    }

    private FileApplyOutcome ApplyOneFile(FileChangePlan file, string originalPath, string? backupPath)
    {
        var tempPath = UniqueTempPath(originalPath);

        try
        {
            fileSystem.WriteAllText(tempPath, file.NewText);
            fileSystem.Move(tempPath, originalPath);
        }
        catch (Exception ex)
        {
            TryDeleteTempFile(tempPath);
            return new FileApplyOutcome(file.Kind, originalPath, backupPath, FileApplyStatus.Failed, $"Write failed: {ex.Message}");
        }

        string? writtenContent;

        try
        {
            writtenContent = fileSystem.ReadAllText(originalPath);
        }
        catch (Exception)
        {
            writtenContent = null;
        }

        if (string.Equals(writtenContent, file.NewText, StringComparison.Ordinal))
        {
            return new FileApplyOutcome(file.Kind, originalPath, backupPath, FileApplyStatus.Applied);
        }

        // Verification failed: the file on disk does not match what we
        // meant to write. Auto-restore this one file so a failed apply
        // never leaves a half-written or corrupted settings file behind.
        var restoreError = RestoreOneFile(file.Kind, originalPath, backupPath);
        var message = restoreError is null
            ? "Verification failed after writing; the file was restored from its backup."
            : $"Verification failed after writing, and restoring from backup also failed: {restoreError}";

        return new FileApplyOutcome(file.Kind, originalPath, backupPath, FileApplyStatus.Failed, message);
    }

    /// <summary>
    /// Restores every file in a <see cref="BackupManifest"/> back to its
    /// pre-apply content (or deletes it, if it did not exist before
    /// apply), using the same atomic-write approach as <see cref="Execute"/>.
    /// </summary>
    public RestoreResult Restore(BackupManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var outcomes = ImmutableArray.CreateBuilder<FileRestoreOutcome>();

        foreach (var entry in manifest.Entries)
        {
            var error = RestoreOneFile(entry.Kind, entry.OriginalPath, entry.BackupPath);
            outcomes.Add(error is null
                ? new FileRestoreOutcome(entry.Kind, entry.OriginalPath, FileRestoreStatus.Restored)
                : new FileRestoreOutcome(entry.Kind, entry.OriginalPath, FileRestoreStatus.Failed, error));
        }

        return new RestoreResult(outcomes.ToImmutable());
    }

    /// <summary>Restores one file; returns null on success, or an error message on failure.</summary>
    private string? RestoreOneFile(DocumentKind kind, string originalPath, string? backupPath)
    {
        try
        {
            if (backupPath is null)
            {
                // The file did not exist before apply, so "restoring" means
                // removing whatever apply wrote.
                // VERIFY: confirm the restore UI (step E8) warns before
                // deleting a file the user may have since edited by hand.
                fileSystem.DeleteFile(originalPath);
                return null;
            }

            var backupContent = fileSystem.ReadAllText(backupPath);
            var tempPath = UniqueTempPath(originalPath);
            fileSystem.Copy(backupPath, tempPath);
            fileSystem.Move(tempPath, originalPath);

            var writtenContent = fileSystem.ReadAllText(originalPath);
            return string.Equals(writtenContent, backupContent, StringComparison.Ordinal)
                ? null
                : "Restored content did not verify.";
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private void TryDeleteTempFile(string tempPath)
    {
        try
        {
            fileSystem.DeleteFile(tempPath);
        }
        catch
        {
            // Best-effort cleanup only; the original failure is what gets reported.
        }
    }

    private static string UniqueTempPath(string originalPath) => $"{originalPath}.synex-tmp-{Guid.NewGuid():N}";

    private static string SafeFileName(DocumentKind kind)
    {
        var builder = new StringBuilder(kind.Value.Length);

        foreach (var c in kind.Value)
        {
            builder.Append(char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-' ? c : '_');
        }

        return builder.ToString();
    }
}

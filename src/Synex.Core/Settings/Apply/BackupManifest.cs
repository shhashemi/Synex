using System.Collections.Immutable;

namespace Synex.Core.Settings.Apply;

/// <summary>
/// One file's backup record: where its pre-apply content was copied to
/// (if it existed at all), so <see cref="ApplyExecutor.Restore"/> knows
/// exactly what to write back for a one-click restore.
/// </summary>
public sealed class BackupManifestEntry(DocumentKind kind, string originalPath, string? backupPath)
{
    public DocumentKind Kind { get; } = kind;

    public string OriginalPath { get; } = originalPath;

    /// <summary>
    /// Null when the original file did not exist before apply (so there
    /// was nothing to back up); restoring such an entry means deleting
    /// whatever apply wrote, not writing back content.
    /// </summary>
    public string? BackupPath { get; } = backupPath;
}

/// <summary>
/// The full record of one apply run's backups: a timestamped id (also
/// used as the backup folder name) plus one <see cref="BackupManifestEntry"/>
/// per file that was touched. Produced by <see cref="ApplyExecutor.Execute"/>
/// and consumed by <see cref="ApplyExecutor.Restore"/> — this is the
/// payload the backup/restore screen (step E8) persists and shows.
/// </summary>
public sealed class BackupManifest(string backupId, string backupDirectory, ImmutableArray<BackupManifestEntry> entries)
{
    public string BackupId { get; } = backupId;

    public string BackupDirectory { get; } = backupDirectory;

    public ImmutableArray<BackupManifestEntry> Entries { get; } = entries;
}

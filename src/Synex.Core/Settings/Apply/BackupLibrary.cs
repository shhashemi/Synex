using System.Globalization;
using System.Text.Json;
using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Settings.Apply;

/// <summary>One restorable backup folder.</summary>
/// <param name="AccountId">Personal data: show locally, never log.</param>
public sealed record BackupInfo(
    GameDefinition Definition,
    BackupManifest Manifest,
    DateTimeOffset CreatedAtUtc,
    string AccountId);

public enum RestoreOutcomeKind
{
    /// <summary>A game or launcher is running; nothing was touched.</summary>
    Blocked,

    Restored,

    /// <summary>At least one file could not be restored.</summary>
    Failed,
}

public sealed record RestoreReport(RestoreOutcomeKind Kind, IReadOnlyList<LauncherProcess> Running);

/// <summary>
/// Lists and restores the backups under <c>root/&lt;gameId&gt;/&lt;utc&gt;/</c>.
/// A manifest is only trusted if every file it names is a settings file of a
/// detected account and every copy lies in the backup's own folder.
/// </summary>
public sealed class BackupLibrary(
    string root,
    IFileSystem fileSystem,
    IRunningProcessChecker processes,
    IAccountDiscovery accounts,
    IClock clock)
{
    private const string IdFormat = "yyyyMMdd_HHmmss_fff";

    /// <summary>All valid backups, newest first. Reads the real disk folder.</summary>
    public IReadOnlyList<BackupInfo> List(IEnumerable<GameDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);

        var result = new List<BackupInfo>();

        foreach (var definition in definitions)
        {
            var gameFolder = Path.Combine(root, definition.GameId);
            if (!Directory.Exists(gameFolder))
            {
                continue;
            }

            var found = accounts.Discover(definition.AccountSource.Kind);

            foreach (var folder in Directory.EnumerateDirectories(gameFolder))
            {
                var name = Path.GetFileName(folder);
                if (name.Length < IdFormat.Length
                    || !DateTimeOffset.TryParseExact(
                        name[..IdFormat.Length],
                        IdFormat,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal,
                        out var created))
                {
                    continue;
                }

                try
                {
                    var manifest = BackupManifestStorage.Load(folder, fileSystem);
                    var account = FindAccount(definition, manifest, found);
                    if (account is not null)
                    {
                        result.Add(new BackupInfo(definition, manifest, created, account.AccountId));
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
                    or ArgumentException or NullReferenceException)
                {
                    // A damaged backup folder is skipped and left in place.
                }
            }
        }

        return result.OrderByDescending(b => b.CreatedAtUtc).ToList();
    }

    /// <summary>
    /// Restores a listed backup. The current files are backed up first, so a
    /// restore can itself be undone.
    /// </summary>
    public RestoreReport Restore(BackupInfo backup)
    {
        ArgumentNullException.ThrowIfNull(backup);

        var running = processes.FindRunning(backup.Definition.LaunchersToClose);
        if (running.Count > 0)
        {
            return new RestoreReport(RestoreOutcomeKind.Blocked, running);
        }

        // Re-validate: the folder may have changed since it was listed.
        var manifest = BackupManifestStorage.Load(backup.Manifest.BackupDirectory, fileSystem);
        if (FindAccount(backup.Definition, manifest, accounts.Discover(backup.Definition.AccountSource.Kind)) is null)
        {
            throw new InvalidDataException("The backup does not match a detected account.");
        }

        BackUpCurrent(backup.Definition.GameId, manifest);

        var result = new ApplyExecutor(fileSystem, clock).Restore(manifest);

        return new RestoreReport(result.AllSucceeded ? RestoreOutcomeKind.Restored : RestoreOutcomeKind.Failed, []);
    }

    private void BackUpCurrent(string gameId, BackupManifest source)
    {
        var id = clock.UtcNow.ToString(IdFormat, CultureInfo.InvariantCulture) + "_before_restore";
        var folder = fileSystem.CombinePath(root, gameId, id);
        fileSystem.CreateDirectory(folder);

        var entries = new List<BackupManifestEntry>();

        foreach (var entry in source.Entries.Where(e => fileSystem.FileExists(e.OriginalPath)))
        {
            var copy = fileSystem.CombinePath(folder, Path.GetFileName(entry.BackupPath!));
            fileSystem.Copy(entry.OriginalPath, copy);
            entries.Add(new BackupManifestEntry(entry.Kind, entry.OriginalPath, copy));
        }

        BackupManifestStorage.Save(new BackupManifest(id, folder, [.. entries]), fileSystem);
    }

    /// <summary>The account all entries belong to, or null if the manifest cannot be trusted.</summary>
    private GameAccount? FindAccount(
        GameDefinition definition,
        BackupManifest manifest,
        IReadOnlyList<GameAccount> found)
    {
        if (manifest.Entries.IsEmpty)
        {
            return null;
        }

        return found.FirstOrDefault(account => manifest.Entries.All(entry =>
        {
            var file = definition.Files.FirstOrDefault(f => f.DocumentKind == entry.Kind.Value);

            // Apply only rewrites existing files, so a missing copy means a
            // damaged manifest; restoring it would delete the settings file.
            return file is not null
                && entry.BackupPath is not null
                && string.Equals(
                    entry.OriginalPath,
                    fileSystem.CombinePath(account.RootPath, file.RelativePath),
                    StringComparison.OrdinalIgnoreCase)
                && string.Equals(
                    entry.BackupPath,
                    fileSystem.CombinePath(manifest.BackupDirectory, Path.GetFileName(entry.BackupPath)),
                    StringComparison.OrdinalIgnoreCase)
                && fileSystem.FileExists(entry.BackupPath);
        }));
    }
}

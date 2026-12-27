using System.Text.Json;

namespace Synex.Core.Settings.Apply;

/// <summary>Stores a <see cref="BackupManifest"/> as <c>manifest.json</c> inside its backup folder.</summary>
public static class BackupManifestStorage
{
    public const string FileName = "manifest.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static void Save(BackupManifest manifest, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(fileSystem);

        var dto = new ManifestDto(
            manifest.BackupId,
            manifest.Entries.Select(e => new EntryDto(e.Kind.Value, e.OriginalPath, e.BackupPath)).ToList());

        var path = fileSystem.CombinePath(manifest.BackupDirectory, FileName);
        var tempPath = path + ".tmp";
        fileSystem.WriteAllText(tempPath, JsonSerializer.Serialize(dto, JsonOptions));
        fileSystem.Move(tempPath, path);
    }

    /// <summary>Loads the manifest of one backup folder.</summary>
    public static BackupManifest Load(string backupDirectory, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);

        var json = fileSystem.ReadAllText(fileSystem.CombinePath(backupDirectory, FileName));
        var dto = JsonSerializer.Deserialize<ManifestDto>(json, JsonOptions)
            ?? throw new JsonException("Backup manifest deserialized to null.");

        return new BackupManifest(
            dto.BackupId,
            backupDirectory,
            [.. dto.Entries.Select(e => new BackupManifestEntry(new DocumentKind(e.Kind), e.OriginalPath, e.BackupPath))]);
    }

    private sealed record ManifestDto(string BackupId, List<EntryDto> Entries);

    private sealed record EntryDto(string Kind, string OriginalPath, string? BackupPath);
}

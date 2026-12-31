using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;

namespace Synex.Core.Profiles;

/// <summary>
/// JSON read/write for a <see cref="GameProfile"/>: a plain, versioned
/// file format decoupled from the rich domain type above, the same
/// separation B4 uses for game definitions (a DTO for serialization, a
/// richer type for everything else).
/// </summary>
public static class ProfileStorage
{
    /// <summary>
    /// Bumped if the on-disk shape ever changes incompatibly. Not
    /// enforced yet (no older format exists to migrate from) — reserved
    /// for when it is needed.
    /// </summary>
    public const int CurrentFormatVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private sealed class ProfileFileDto
    {
        public int FormatVersion { get; set; }

        public required string Id { get; set; }

        public required string GameId { get; set; }

        public required string Name { get; set; }

        public required DateTimeOffset CreatedAtUtc { get; set; }

        public required DateTimeOffset UpdatedAtUtc { get; set; }

        public List<ProfileDocumentDto> Documents { get; set; } = [];
    }

    private sealed class ProfileDocumentDto
    {
        public required string DocumentKind { get; set; }

        public required string RawText { get; set; }
    }

    public static string Serialize(GameProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var dto = new ProfileFileDto
        {
            FormatVersion = CurrentFormatVersion,
            Id = profile.Id,
            GameId = profile.GameId,
            Name = profile.Name,
            CreatedAtUtc = profile.CreatedAtUtc,
            UpdatedAtUtc = profile.UpdatedAtUtc,
            Documents = profile.Documents
                .Select(document => new ProfileDocumentDto { DocumentKind = document.Kind.Value, RawText = document.RawText })
                .ToList(),
        };

        return JsonSerializer.Serialize(dto, JsonOptions);
    }

    /// <exception cref="JsonException">The JSON is malformed or missing a required field.</exception>
    public static GameProfile Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        var dto = JsonSerializer.Deserialize<ProfileFileDto>(json, JsonOptions)
            ?? throw new JsonException("Profile JSON deserialized to null.");

        var documents = dto.Documents.Select(document => new ProfileDocument(new DocumentKind(document.DocumentKind), document.RawText));

        return GameProfile.Restore(dto.Id, dto.GameId, dto.Name, dto.CreatedAtUtc, dto.UpdatedAtUtc, documents);
    }

    /// <summary>
    /// Writes a profile to <paramref name="path"/> atomically (temp file
    /// in the same location, then an atomic move) via the B8
    /// <see cref="IFileSystem"/> abstraction — so this is testable the
    /// same way <see cref="ApplyExecutor"/> is, without touching a real
    /// disk. This is a low-level single-file write; the local profile
    /// *library* (naming convention, listing, overwrite rules) is step E3.
    /// </summary>
    public static void SaveToFile(GameProfile profile, IFileSystem fileSystem, string path)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var json = Serialize(profile);
        var tempPath = $"{path}.synex-tmp-{Guid.NewGuid():N}";

        fileSystem.WriteAllText(tempPath, json);
        fileSystem.Move(tempPath, path);
    }

    public static GameProfile LoadFromFile(IFileSystem fileSystem, string path)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return Deserialize(fileSystem.ReadAllText(path));
    }
}

using System.Text.Json;
using Synex.Core.Settings.Apply;

namespace Synex.Core.Profiles;

/// <summary>
/// Remembers one profile's link between its local file and its server
/// record, so a later sync can tell which side changed since the two were
/// last brought together. <see cref="RemoteId"/> never equals the local
/// <see cref="GameProfile.Id"/> — the server assigns its own id on create
/// (see <c>Synex.Server.Profiles.ProfilesService.CreateAsync</c>).
/// </summary>
public sealed record SyncLink(Guid RemoteId, DateTimeOffset LastSyncedLocalUpdatedAtUtc, DateTimeOffset LastSyncedRemoteUpdatedAtUtc);

/// <summary>
/// Persists the local-profile-id to <see cref="SyncLink"/> map in a
/// single JSON file, through the same B8 <see cref="IFileSystem"/>
/// abstraction the rest of Profiles storage uses. This file is local sync
/// bookkeeping only: it is never uploaded and holds nothing the server
/// does not already have.
/// </summary>
public sealed class SyncLinkStore(string path, IFileSystem fileSystem)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Returns an empty map if the file is missing or unreadable, so a damaged bookkeeping file never fails a whole sync.</summary>
    public Dictionary<string, SyncLink> Load()
    {
        if (!fileSystem.FileExists(path))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, SyncLink>>(fileSystem.ReadAllText(path), JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public void Save(Dictionary<string, SyncLink> links)
    {
        ArgumentNullException.ThrowIfNull(links);

        // Nothing else guarantees the profiles folder already exists (e.g. a
        // fresh account with no local profiles synced from an empty server).
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            fileSystem.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(links, JsonOptions);
        var tempPath = $"{path}.synex-tmp-{Guid.NewGuid():N}";

        fileSystem.WriteAllText(tempPath, json);
        fileSystem.Move(tempPath, path);
    }
}

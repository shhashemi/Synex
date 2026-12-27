using System.Text.Json;
using Synex.Core.Settings.Apply;

namespace Synex.Core.Profiles;

/// <summary>The local profile library: one JSON file per profile in a single folder.</summary>
public sealed class ProfileRepository(string directory, IFileSystem fileSystem)
{
    private const string Extension = ".json";

    /// <summary>Creates or replaces the profile's file.</summary>
    public void Save(GameProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        fileSystem.CreateDirectory(directory);
        ProfileStorage.SaveToFile(profile, fileSystem, PathFor(profile.Id));
    }

    public void Delete(string id) => fileSystem.DeleteFile(PathFor(id));

    /// <summary>
    /// Loads every readable profile, newest first. Damaged files, and files not
    /// named after their id, are skipped and left in place. Lists the real disk folder.
    /// </summary>
    public IReadOnlyList<GameProfile> List()
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var profiles = new List<GameProfile>();

        foreach (var path in Directory.EnumerateFiles(directory, "*" + Extension))
        {
            try
            {
                var profile = ProfileStorage.LoadFromFile(fileSystem, path);

                // A renamed or copied file could not be updated or deleted by id.
                if (string.Equals(Path.GetFileNameWithoutExtension(path), profile.Id, StringComparison.OrdinalIgnoreCase))
                {
                    profiles.Add(profile);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
            {
                // Skipped; one bad file must not hide the rest.
            }
        }

        return profiles.OrderByDescending(p => p.UpdatedAtUtc).ToList();
    }

    // Ids become file names, so only the generated hex/dash form is accepted.
    private string PathFor(string id) =>
        Guid.TryParse(id, out _)
            ? fileSystem.CombinePath(directory, id + Extension)
            : throw new ArgumentException("Profile id must be a GUID.", nameof(id));
}

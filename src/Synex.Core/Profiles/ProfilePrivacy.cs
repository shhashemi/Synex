using Synex.Core.Settings;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Profiles;

/// <summary>
/// Re-applies the capture-time privacy rules to an already saved profile, which
/// may have been edited by hand or received from someone else.
/// </summary>
public static class ProfilePrivacy
{
    /// <summary>
    /// Removes private settings, redacted identifiers and documents the game
    /// definition does not list. Returns the same instance if nothing changed.
    /// </summary>
    public static GameProfile Scrub(GameDefinition definition, GameProfile profile, DateTimeOffset updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(profile);

        if (!string.Equals(definition.GameId, profile.GameId, StringComparison.Ordinal))
        {
            throw new ArgumentException("The profile belongs to another game.", nameof(profile));
        }

        var documents = new List<ProfileDocument>();
        var changed = false;

        foreach (var document in profile.Documents)
        {
            var file = definition.Files.FirstOrDefault(f => new DocumentKind(f.DocumentKind) == document.Kind);
            if (file is null)
            {
                changed = true;
                continue;
            }

            var text = ProfileSnapshotBuilder.Clean(file, document.RawText, []);
            changed |= !string.Equals(text, document.RawText, StringComparison.Ordinal);
            documents.Add(new ProfileDocument(document.Kind, text));
        }

        return changed ? profile.WithDocuments(documents, updatedAtUtc) : profile;
    }
}

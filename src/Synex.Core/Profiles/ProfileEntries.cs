using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Ini;
using Synex.Core.Settings.KeyValues;
using Synex.Core.Settings.Selection;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Profiles;

/// <summary>Reads the settings a profile offers for applying.</summary>
public static class ProfileEntries
{
    /// <summary>
    /// Parses and classifies the profile's documents. Private settings are
    /// left out even if the file contains them (it may have been edited), as
    /// are documents the game definition does not list.
    /// </summary>
    public static IReadOnlyList<ClassifiedSettingEntry> Read(
        GameDefinition definition,
        GameProfile profile,
        SettingsCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(profile);

        if (!string.Equals(definition.GameId, profile.GameId, StringComparison.Ordinal))
        {
            throw new ArgumentException("The profile belongs to another game.", nameof(profile));
        }

        var result = new List<ClassifiedSettingEntry>();

        foreach (var file in definition.Files)
        {
            var kind = new DocumentKind(file.DocumentKind);
            var document = profile.GetDocumentOrDefault(kind);
            if (document is null)
            {
                continue;
            }

            var parsed = file.StorageType switch
            {
                SettingsStorageType.Ini => IniDocument.Parse(kind, document.RawText).ToSettingsDocument(),
                SettingsStorageType.KeyValues => KeyValuesDocument.Parse(kind, document.RawText).ToSettingsDocument(),
                _ => throw new NotSupportedException($"Unsupported storage type '{file.StorageType}'."),
            };

            result.AddRange(SettingsClassifier.Classify(parsed, catalog)
                .Where(e => !PrivateSettingRules.IsPrivate(e.Entry.Path, file.PrivateSettings)));
        }

        return result;
    }

    /// <summary>Known settings that do not depend on the machine; everything else is opt-in.</summary>
    public static SettingsSelection DefaultSelection(IEnumerable<ClassifiedSettingEntry> entries) =>
        SettingsSelection.Of(entries.Where(e => e.IsKnown && !e.IsMachineSpecific).Select(e => e.Entry.Id));
}

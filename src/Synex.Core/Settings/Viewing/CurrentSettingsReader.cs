using Synex.Core.Detection;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Ini;
using Synex.Core.Settings.KeyValues;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Settings.Viewing;

/// <summary>A settings file that exists but could not be read or parsed.</summary>
/// <param name="DocumentKind">Which file.</param>
/// <param name="Error">Exception type name only; messages may contain personal paths.</param>
public sealed record SettingsReadFailure(string DocumentKind, string Error);

/// <summary>Everything read for one account.</summary>
public sealed record CurrentSettings(
    IReadOnlyList<ClassifiedSettingEntry> Entries,
    IReadOnlyList<SettingsReadFailure> Failures);

/// <summary>Reads and classifies an account's settings files. Never writes.</summary>
public static class CurrentSettingsReader
{
    public static CurrentSettings Read(GameDefinition definition, GameAccount account, SettingsCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(catalog);

        var documents = new List<SettingsDocument>();
        var failures = new List<SettingsReadFailure>();

        // Definitions are validated on load, so relative paths cannot leave the root.
        foreach (var file in definition.Files.Where(f => f.AllowedRoot == account.Kind))
        {
            var path = Path.Combine(account.RootPath, file.RelativePath);
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                documents.Add(Parse(file, File.ReadAllText(path)));
            }
            catch (Exception ex)
            {
                // One bad file must not hide the others.
                failures.Add(new SettingsReadFailure(file.DocumentKind, ex.GetType().Name));
            }
        }

        return new CurrentSettings(SettingsClassifier.Classify(documents, catalog), failures);
    }

    private static SettingsDocument Parse(GameFileDefinition file, string text)
    {
        var kind = new DocumentKind(file.DocumentKind);

        return file.StorageType switch
        {
            SettingsStorageType.Ini => IniDocument.Parse(kind, text).ToSettingsDocument(),
            SettingsStorageType.KeyValues => KeyValuesDocument.Parse(kind, text).ToSettingsDocument(),
            _ => throw new NotSupportedException(),
        };
    }
}

using Synex.Core.Detection;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Synex.Core.Settings.Ini;
using Synex.Core.Settings.KeyValues;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Profiles;

/// <summary>
/// Captures an account's settings files as profile documents. Personal data
/// never enters a profile: private settings are removed, known identifiers
/// are redacted, and any setting touched by redaction is dropped, so an
/// apply leaves the target's own value in place.
/// </summary>
public static class ProfileSnapshotBuilder
{
    // Shorter identifiers would match ordinary numbers inside values.
    private const int MinimumIdentifierLength = 5;

    private const string RedactionMarker = "[REDACTED]";

    /// <summary>
    /// Returns one document per existing settings file. A file that cannot be
    /// read throws, so a partial profile is never saved silently.
    /// </summary>
    public static IReadOnlyList<ProfileDocument> Capture(
        GameDefinition definition,
        GameAccount account,
        IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(fileSystem);

        string[] identifiers = account.AccountId.Length >= MinimumIdentifierLength ? [account.AccountId] : [];
        var documents = new List<ProfileDocument>();

        foreach (var file in definition.Files.Where(f => f.AllowedRoot == account.Kind))
        {
            var path = fileSystem.CombinePath(account.RootPath, file.RelativePath);
            if (!fileSystem.FileExists(path))
            {
                continue;
            }

            var text = Clean(file, fileSystem.ReadAllText(path), identifiers);
            documents.Add(new ProfileDocument(new DocumentKind(file.DocumentKind), text));
        }

        return documents;
    }

    /// <summary>Removes private settings and redacted values from one settings file.</summary>
    internal static string Clean(GameFileDefinition file, string rawText, IReadOnlyList<string> identifiers)
    {
        var kind = new DocumentKind(file.DocumentKind);
        var text = Remove(
            file.StorageType,
            kind,
            rawText,
            (settingPath, _) => PrivateSettingRules.IsPrivate(settingPath, file.PrivateSettings));

        return Remove(
            file.StorageType,
            kind,
            ProfileSanitizer.Sanitize(text, identifiers),
            (_, value) => value.Contains(RedactionMarker, StringComparison.Ordinal));
    }

    private static string Remove(
        SettingsStorageType storageType,
        DocumentKind kind,
        string text,
        Func<SettingPath, string, bool> shouldRemove) => storageType switch
        {
            SettingsStorageType.Ini => IniDocument.Parse(kind, text).WithoutEntries(shouldRemove).Render(),
            SettingsStorageType.KeyValues => KeyValuesDocument.Parse(kind, text).WithoutEntries(shouldRemove).Render(),
            _ => throw new NotSupportedException($"Unsupported storage type '{storageType}'."),
        };
}

namespace Synex.Core.Settings.Catalog;

/// <summary>
/// One parsed <see cref="SettingEntry"/> together with its classification
/// result: either the matching <see cref="Catalog.CatalogEntry"/> (known),
/// or none (unknown — grouped under <see cref="SettingCategory.Other"/>,
/// "Other/Advanced", per docs/SPEC.md).
/// </summary>
public sealed class ClassifiedSettingEntry
{
    public SettingEntry Entry { get; }

    public CatalogEntry? CatalogEntry { get; }

    public bool IsKnown => CatalogEntry is not null;

    /// <summary>The catalog's category if known, otherwise <see cref="SettingCategory.Other"/>.</summary>
    public SettingCategory Category => CatalogEntry?.Category ?? SettingCategory.Other;

    /// <summary>The catalog's Persian label if known, otherwise null (callers fall back to the raw key).</summary>
    public string? Label => CatalogEntry?.Label;

    /// <summary>
    /// Whether this setting depends on the current machine. Unknown
    /// settings are conservatively treated as not machine-specific, since
    /// there is no catalog information to say otherwise.
    /// </summary>
    public bool IsMachineSpecific => CatalogEntry?.IsMachineSpecific ?? false;

    public ClassifiedSettingEntry(SettingEntry entry, CatalogEntry? catalogEntry)
    {
        Entry = entry;
        CatalogEntry = catalogEntry;
    }
}

/// <summary>
/// Classifies every entry of a <see cref="SettingsDocument"/> against a
/// <see cref="SettingsCatalog"/>, so the current-settings viewer (E2),
/// selection tree (B6) and diff engine can group and label known settings
/// while still showing unknown ones under "Other/Advanced" instead of
/// silently dropping them.
/// </summary>
public static class SettingsClassifier
{
    public static IReadOnlyList<ClassifiedSettingEntry> Classify(SettingsDocument document, SettingsCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(catalog);

        var results = new List<ClassifiedSettingEntry>(document.Entries.Length);

        foreach (var entry in document.Entries)
        {
            var catalogEntry = catalog.GetOrDefault(entry.Id);
            results.Add(new ClassifiedSettingEntry(entry, catalogEntry));
        }

        return results;
    }

    /// <summary>Convenience overload: classifies entries from several documents at once (e.g. all of a game's files).</summary>
    public static IReadOnlyList<ClassifiedSettingEntry> Classify(IEnumerable<SettingsDocument> documents, SettingsCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(documents);

        var results = new List<ClassifiedSettingEntry>();

        foreach (var document in documents)
        {
            results.AddRange(Classify(document, catalog));
        }

        return results;
    }
}

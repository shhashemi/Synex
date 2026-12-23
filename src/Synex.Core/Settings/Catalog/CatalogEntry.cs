using System.Collections.Immutable;

namespace Synex.Core.Settings.Catalog;

/// <summary>
/// Persian metadata for one known setting: what to call it, what it does,
/// which group it belongs to in the UI, and whether it depends on this
/// specific machine (resolution, refresh rate, monitor index, GPU
/// adapter) and so should be treated with extra care when applying a
/// profile to a different PC.
/// </summary>
public sealed class CatalogEntry
{
    public SettingId Id { get; }

    /// <summary>Short Persian label shown in the settings list.</summary>
    public string Label { get; }

    /// <summary>Longer Persian explanation of what this setting does. Optional.</summary>
    public string? Description { get; }

    public SettingCategory Category { get; }

    /// <summary>
    /// True for settings tied to this specific machine (resolution,
    /// refresh rate, monitor index, adapter, ...) rather than to the
    /// player's preferences — the selective-apply UI (B6) and apply
    /// planner (B7) use this to warn before carrying such a value to a
    /// different PC.
    /// </summary>
    public bool IsMachineSpecific { get; }

    public CatalogEntry(SettingId id, string label, SettingCategory category, bool isMachineSpecific = false, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            throw new ArgumentException("Label cannot be null or whitespace.", nameof(label));
        }

        Id = id;
        Label = label;
        Category = category;
        IsMachineSpecific = isMachineSpecific;
        Description = description;
    }
}

/// <summary>
/// A lookup table of <see cref="CatalogEntry"/> values by stable setting
/// id, used by <see cref="SettingsClassifier"/> to tell known settings
/// from unknown ones. Typically built per game (its concrete data is
/// added in steps C5–C8), but nothing here is game-specific.
/// </summary>
public sealed class SettingsCatalog
{
    private readonly ImmutableDictionary<SettingId, CatalogEntry> _byId;

    private SettingsCatalog(ImmutableDictionary<SettingId, CatalogEntry> byId) => _byId = byId;

    public static SettingsCatalog Create(IEnumerable<CatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var byId = ImmutableDictionary.CreateBuilder<SettingId, CatalogEntry>();

        foreach (var entry in entries)
        {
            if (!byId.TryAdd(entry.Id, entry))
            {
                throw new ArgumentException($"Duplicate catalog entry for setting id '{entry.Id}'.", nameof(entries));
            }
        }

        return new SettingsCatalog(byId.ToImmutable());
    }

    public static SettingsCatalog Empty { get; } = new(ImmutableDictionary<SettingId, CatalogEntry>.Empty);

    public bool TryGet(SettingId id, out CatalogEntry entry) => _byId.TryGetValue(id, out entry!);

    public CatalogEntry? GetOrDefault(SettingId id) => _byId.GetValueOrDefault(id);

    public int Count => _byId.Count;
}

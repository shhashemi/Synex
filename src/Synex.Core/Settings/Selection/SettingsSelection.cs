using System.Collections.Immutable;

namespace Synex.Core.Settings.Selection;

/// <summary>
/// The single source of truth for "which settings should be applied":
/// an immutable set of selected <see cref="SettingId"/>s. Whole-category
/// and "select everything" toggles, and the tri-state checkbox tree
/// itself, are computed views over this set (see
/// <see cref="SettingSelectionTree"/>) rather than separate state, so
/// there is never a conflict between a category's checkbox and its
/// individual settings.
/// </summary>
/// <remarks>
/// Serializable by design, without taking a dependency on any particular
/// serializer: <see cref="ToIdStrings"/>/<see cref="FromIdStrings"/> round
/// trip through a plain list of strings a caller can hand to JSON (or
/// anything else) directly.
/// </remarks>
public sealed class SettingsSelection
{
    private readonly ImmutableHashSet<SettingId> _selectedIds;

    private SettingsSelection(ImmutableHashSet<SettingId> selectedIds) => _selectedIds = selectedIds;

    public static SettingsSelection Empty { get; } = new(ImmutableHashSet<SettingId>.Empty);

    public static SettingsSelection Of(IEnumerable<SettingId> ids) => new(ids.ToImmutableHashSet());

    public int Count => _selectedIds.Count;

    public bool IsSelected(SettingId id) => _selectedIds.Contains(id);

    public SettingsSelection WithSelected(SettingId id) => new(_selectedIds.Add(id));

    public SettingsSelection WithDeselected(SettingId id) => new(_selectedIds.Remove(id));

    public SettingsSelection WithSelected(IEnumerable<SettingId> ids) => new(_selectedIds.Union(ids));

    public SettingsSelection WithDeselected(IEnumerable<SettingId> ids) => new(_selectedIds.Except(ids));

    /// <summary>Returns the selected ids as plain strings, sorted for a stable, diff-friendly serialized form.</summary>
    public IReadOnlyList<string> ToIdStrings() =>
        _selectedIds.Select(id => id.Value).OrderBy(value => value, StringComparer.Ordinal).ToImmutableArray();

    public static SettingsSelection FromIdStrings(IEnumerable<string> ids) => Of(ids.Select(SettingId.FromValue));
}

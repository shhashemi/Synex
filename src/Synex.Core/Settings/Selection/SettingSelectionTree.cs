using System.Collections.Immutable;
using Synex.Core.Settings.Catalog;

namespace Synex.Core.Settings.Selection;

/// <summary>Tri-state checkbox status: none, some, or all of a group's settings are selected.</summary>
public enum TriState
{
    None,
    Partial,
    All,
}

/// <summary>One selectable setting in the tree, with its current checkbox state.</summary>
public sealed class SettingLeafNode(ClassifiedSettingEntry entry, bool isSelected)
{
    public ClassifiedSettingEntry Entry { get; } = entry;

    public bool IsSelected { get; } = isSelected;
}

/// <summary>One category group in the tree (e.g. "Video"), with its own tri-state checkbox.</summary>
public sealed class SettingCategoryNode(SettingCategory category, ImmutableArray<SettingLeafNode> leaves)
{
    public SettingCategory Category { get; } = category;

    public ImmutableArray<SettingLeafNode> Leaves { get; } = leaves;

    public TriState State { get; } = ComputeState(leaves);

    private static TriState ComputeState(ImmutableArray<SettingLeafNode> leaves)
    {
        if (leaves.IsEmpty)
        {
            return TriState.None;
        }

        var selectedCount = leaves.Count(leaf => leaf.IsSelected);

        if (selectedCount == 0)
        {
            return TriState.None;
        }

        return selectedCount == leaves.Length ? TriState.All : TriState.Partial;
    }
}

/// <summary>
/// The read-only, computed tri-state tree behind the selective-apply UI
/// (step E5): classified settings (B5) grouped by category, each leaf and
/// category carrying whether it is currently selected under a given
/// <see cref="SettingsSelection"/>. Rebuilt (cheaply — it is just
/// grouping) whenever the selection changes; the selection itself, not
/// this tree, is what gets persisted.
/// </summary>
public sealed class SettingSelectionTree
{
    /// <summary>
    /// Category display order — matches the order settings are
    /// introduced in docs/SPEC.md, with "Other/Advanced" always last.
    /// </summary>
    private static readonly ImmutableArray<SettingCategory> CategoryOrder =
    [
        SettingCategory.KeyBindings,
        SettingCategory.Video,
        SettingCategory.Audio,
        SettingCategory.Mouse,
        SettingCategory.CrosshairGameplay,
        SettingCategory.Other,
    ];

    public ImmutableArray<SettingCategoryNode> Categories { get; }

    public TriState OverallState { get; }

    private SettingSelectionTree(ImmutableArray<SettingCategoryNode> categories, TriState overallState)
    {
        Categories = categories;
        OverallState = overallState;
    }

    public static SettingSelectionTree Build(IReadOnlyList<ClassifiedSettingEntry> entries, SettingsSelection selection)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(selection);

        var byCategory = entries
            .GroupBy(entry => entry.Category)
            .ToDictionary(group => group.Key, group => group.ToImmutableArray());

        var categories = ImmutableArray.CreateBuilder<SettingCategoryNode>();

        foreach (var category in CategoryOrder)
        {
            if (!byCategory.TryGetValue(category, out var classifiedEntries))
            {
                continue;
            }

            var leaves = classifiedEntries
                .Select(entry => new SettingLeafNode(entry, selection.IsSelected(entry.Entry.Id)))
                .ToImmutableArray();

            categories.Add(new SettingCategoryNode(category, leaves));
        }

        var allLeaves = categories.SelectMany(category => category.Leaves).ToImmutableArray();
        var overallState = ComputeOverallState(allLeaves);

        return new SettingSelectionTree(categories.ToImmutable(), overallState);
    }

    private static TriState ComputeOverallState(ImmutableArray<SettingLeafNode> leaves)
    {
        if (leaves.IsEmpty)
        {
            return TriState.None;
        }

        var selectedCount = leaves.Count(leaf => leaf.IsSelected);

        if (selectedCount == 0)
        {
            return TriState.None;
        }

        return selectedCount == leaves.Length ? TriState.All : TriState.Partial;
    }

    /// <summary>All setting ids in this tree, regardless of category — the universe for a "select everything" toggle.</summary>
    public IEnumerable<SettingId> AllIds => Categories.SelectMany(category => category.Leaves).Select(leaf => leaf.Entry.Entry.Id);

    /// <summary>The setting ids in one category — the universe for that category's checkbox toggle.</summary>
    public IEnumerable<SettingId> IdsInCategory(SettingCategory category) =>
        Categories.FirstOrDefault(node => node.Category == category)?.Leaves.Select(leaf => leaf.Entry.Entry.Id) ?? [];
}

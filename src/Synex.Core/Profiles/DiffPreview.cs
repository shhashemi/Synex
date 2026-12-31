using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Selection;

namespace Synex.Core.Profiles;

/// <summary>One selected setting that would not stay as it is.</summary>
/// <param name="Entry">The profile's entry.</param>
/// <param name="CurrentValue">The target's value, or null if the target lacks the setting.</param>
public sealed record DiffPreviewItem(ClassifiedSettingEntry Entry, string? CurrentValue)
{
    public string NewValue => Entry.Entry.RawValue;

    /// <summary>The apply planner only rewrites existing settings, so these are not written.</summary>
    public bool IsMissingInTarget => CurrentValue is null;
}

/// <summary>What applying the selection would do.</summary>
public sealed record DiffPreview(IReadOnlyList<DiffPreviewItem> Items, int UnchangedCount)
{
    public int ChangedCount => Items.Count(i => !i.IsMissingInTarget);

    public int MissingCount => Items.Count(i => i.IsMissingInTarget);

    /// <summary>Compares the selected profile settings with the target's; items keep the profile's order.</summary>
    public static DiffPreview Build(
        IReadOnlyList<ClassifiedSettingEntry> profile,
        IReadOnlyList<ClassifiedSettingEntry> current,
        SettingsSelection selection)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(current);

        var diff = SettingsDiffEngine
            .Diff(current.Select(e => e.Entry), profile.Select(e => e.Entry), selection)
            .ToDictionary(d => d.Id);

        var items = new List<DiffPreviewItem>();
        var unchanged = 0;

        foreach (var entry in profile)
        {
            if (!diff.TryGetValue(entry.Entry.Id, out var difference))
            {
                continue;
            }

            if (difference.Status == SettingDiffStatus.Unchanged)
            {
                unchanged++;
            }
            else if (difference.Status is SettingDiffStatus.Changed or SettingDiffStatus.Added)
            {
                items.Add(new DiffPreviewItem(entry, difference.CurrentValue));
            }
        }

        return new DiffPreview(items, unchanged);
    }
}

namespace Synex.Core.Settings.Selection;

/// <summary>How a selected setting's value compares between "current" and "new".</summary>
public enum SettingDiffStatus
{
    /// <summary>Present on both sides with the same raw value.</summary>
    Unchanged,

    /// <summary>Present on both sides with a different raw value.</summary>
    Changed,

    /// <summary>Only present on the new (target) side.</summary>
    Added,

    /// <summary>Only present on the current side.</summary>
    Removed,
}

/// <summary>One selected setting's current vs. new value, for the apply-preview screen (step E6).</summary>
public sealed class SettingDiffEntry(SettingId id, string? currentValue, string? newValue, SettingDiffStatus status)
{
    public SettingId Id { get; } = id;

    public string? CurrentValue { get; } = currentValue;

    public string? NewValue { get; } = newValue;

    public SettingDiffStatus Status { get; } = status;
}

/// <summary>
/// Compares the live ("current") settings against a profile's saved
/// ("target") settings, restricted to exactly the ids a
/// <see cref="SettingsSelection"/> has chosen — an unselected setting
/// never appears in the diff, and never gets planned for apply (step B7)
/// even if its value differs.
/// </summary>
public static class SettingsDiffEngine
{
    public static IReadOnlyList<SettingDiffEntry> Diff(
        IEnumerable<SettingEntry> current,
        IEnumerable<SettingEntry> target,
        SettingsSelection selection)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(selection);

        var currentById = current.ToDictionary(entry => entry.Id, entry => entry.RawValue);
        var targetById = target.ToDictionary(entry => entry.Id, entry => entry.RawValue);

        var result = new List<SettingDiffEntry>();

        foreach (var id in selection.ToIdStrings().Select(SettingId.FromValue))
        {
            var hasCurrent = currentById.TryGetValue(id, out var currentValue);
            var hasTarget = targetById.TryGetValue(id, out var targetValue);

            var status = (hasCurrent, hasTarget) switch
            {
                (false, true) => SettingDiffStatus.Added,
                (true, false) => SettingDiffStatus.Removed,
                (true, true) when !string.Equals(currentValue, targetValue, StringComparison.Ordinal) => SettingDiffStatus.Changed,
                _ => SettingDiffStatus.Unchanged,
            };

            result.Add(new SettingDiffEntry(id, currentValue, targetValue, status));
        }

        return result;
    }
}

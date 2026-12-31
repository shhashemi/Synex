using System.Collections.Immutable;
using Synex.Core.Settings.Selection;

namespace Synex.Core.Settings.Apply;

/// <summary>
/// Builds a per-file <see cref="ApplyPlan"/> that merges a profile's
/// target values into the current, live documents while preserving
/// everything not selected — comments, formatting, and every setting the
/// user did not choose to apply.
/// </summary>
/// <remarks>
/// Scope note (documented here rather than hidden in behavior): this
/// planner only ever *updates an existing entry's value*; it never
/// invents a brand-new line for a setting that is not already present in
/// the current file (the underlying <c>WithUpdatedValues</c> from B2/B3
/// silently ignores ids it cannot find). A selected setting that is
/// "Added" per <see cref="SettingsDiffEngine"/> (present in the target
/// profile but absent from the current file) is therefore left out of
/// what gets written for that file — there is no line to safely attach
/// it to without guessing a location/section. VERIFY: revisit once real
/// game files are available (C1/C3/C4) whether this ever matters in
/// practice, or whether every known setting always has a baseline entry.
/// </remarks>
public static class ApplyPlanner
{
    /// <summary>
    /// Builds a plan for every document provided. A document whose
    /// selected-and-known values render identically to its original text
    /// is still included, marked <see cref="FilePlanStatus.Unchanged"/>,
    /// so a caller can see the full scope of what was considered.
    /// </summary>
    public static ApplyPlan Plan(
        IEnumerable<EditableSettingsDocument> currentDocuments,
        IReadOnlyDictionary<SettingId, string> targetValuesById,
        SettingsSelection selection)
    {
        ArgumentNullException.ThrowIfNull(currentDocuments);
        ArgumentNullException.ThrowIfNull(targetValuesById);
        ArgumentNullException.ThrowIfNull(selection);

        var files = ImmutableArray.CreateBuilder<FileChangePlan>();

        foreach (var document in currentDocuments)
        {
            files.Add(PlanOneFile(document, targetValuesById, selection));
        }

        return new ApplyPlan(files.ToImmutable());
    }

    private static FileChangePlan PlanOneFile(
        EditableSettingsDocument document,
        IReadOnlyDictionary<SettingId, string> targetValuesById,
        SettingsSelection selection)
    {
        var updates = new Dictionary<SettingId, string>();
        var changedIds = ImmutableArray.CreateBuilder<SettingId>();

        foreach (var currentEntry in document.Snapshot.Entries)
        {
            var id = currentEntry.Id;

            if (!selection.IsSelected(id))
            {
                continue;
            }

            if (!targetValuesById.TryGetValue(id, out var targetValue))
            {
                // Selected but the profile has no value for it (e.g. an
                // "Added"/"Removed" case from the diff engine's point of
                // view) — nothing safe to write for this entry; leave it
                // as-is rather than guessing.
                continue;
            }

            updates[id] = targetValue;

            if (!string.Equals(currentEntry.RawValue, targetValue, StringComparison.Ordinal))
            {
                changedIds.Add(id);
            }
        }

        var newText = updates.Count == 0 ? document.OriginalText : document.RenderWithUpdates(updates);
        var status = string.Equals(newText, document.OriginalText, StringComparison.Ordinal)
            ? FilePlanStatus.Unchanged
            : FilePlanStatus.Modified;

        return new FileChangePlan(document.Kind, document.OriginalText, newText, status, changedIds.ToImmutable());
    }
}

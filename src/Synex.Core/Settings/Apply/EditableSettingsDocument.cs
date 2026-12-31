using Synex.Core.Settings.Ini;
using Synex.Core.Settings.KeyValues;

namespace Synex.Core.Settings.Apply;

/// <summary>
/// A format-neutral wrapper around a parsed B2 <see cref="IniDocument"/>
/// or B3 <see cref="KeyValuesDocument"/>, exposing just what the apply
/// planner needs: the original text, a snapshot of its current entries,
/// and a way to render it again with some values replaced. Keeps
/// <see cref="ApplyPlanner"/> independent of which concrete file format a
/// document happens to be.
/// </summary>
public sealed class EditableSettingsDocument
{
    public DocumentKind Kind { get; }

    /// <summary>The document's entries as they currently stand, before any update.</summary>
    public SettingsDocument Snapshot { get; }

    public string OriginalText { get; }

    private readonly Func<IReadOnlyDictionary<SettingId, string>, string> _renderWithUpdates;

    private EditableSettingsDocument(
        DocumentKind kind,
        SettingsDocument snapshot,
        string originalText,
        Func<IReadOnlyDictionary<SettingId, string>, string> renderWithUpdates)
    {
        Kind = kind;
        Snapshot = snapshot;
        OriginalText = originalText;
        _renderWithUpdates = renderWithUpdates;
    }

    public static EditableSettingsDocument FromIni(IniDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return new EditableSettingsDocument(
            document.Kind,
            document.ToSettingsDocument(),
            document.Render(),
            updates => document.WithUpdatedValues(updates).Render());
    }

    public static EditableSettingsDocument FromKeyValues(KeyValuesDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return new EditableSettingsDocument(
            document.Kind,
            document.ToSettingsDocument(),
            document.Render(),
            updates => document.WithUpdatedValues(updates).Render());
    }

    /// <summary>
    /// Renders this document with the given values substituted in, by
    /// stable id. Ids not present in this document are ignored (same
    /// tolerance as the underlying <c>WithUpdatedValues</c>); everything
    /// else in the file is preserved exactly.
    /// </summary>
    public string RenderWithUpdates(IReadOnlyDictionary<SettingId, string> updates) => _renderWithUpdates(updates);
}

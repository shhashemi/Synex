namespace Synex.Core.Settings;

/// <summary>
/// A single parsed key/value setting at some <see cref="SettingPath"/>
/// inside a document. <see cref="RawValue"/> is the value exactly as found
/// in the source file (no type coercion), so it can always be written
/// back unchanged — type-aware handling (numbers, booleans, enums) is
/// layered on top by the catalog (step B5), not stored here.
/// </summary>
/// <remarks>
/// This is the format-neutral view used by classification, diffing and
/// apply-planning. The concrete, round-trip-safe document types (INI in
/// B2, Valve KeyValues in B3) own comments, blank lines and raw text, and
/// project themselves into a <see cref="SettingsDocument"/> of these for
/// that shared logic to work with.
/// </remarks>
public sealed class SettingEntry
{
    public DocumentKind DocumentKind { get; }

    public SettingPath Path { get; }

    public SettingId Id { get; }

    public string RawValue { get; }

    public SettingEntry(DocumentKind documentKind, SettingPath path, string rawValue)
    {
        DocumentKind = documentKind;
        Path = path;
        Id = SettingId.Create(documentKind, path);
        RawValue = rawValue ?? throw new ArgumentNullException(nameof(rawValue));
    }

    /// <summary>Returns a copy of this entry with a different raw value.</summary>
    public SettingEntry WithRawValue(string rawValue) => new(DocumentKind, Path, rawValue);

    public override string ToString() => $"{Id} = {RawValue}";
}

namespace Synex.Core.Settings.Ini;

/// <summary>
/// One physical line of a parsed INI file (without its line terminator).
/// Every line is kept, even ones the parser does not understand, so a
/// document that is never edited renders back byte-for-byte identical to
/// its source (see <see cref="IniDocument"/>).
/// </summary>
public abstract class IniLine
{
    /// <summary>Renders this line back to text, without a trailing line terminator.</summary>
    public abstract string Render();
}

/// <summary>
/// A line kept verbatim: blank lines, comments (<c>;</c> or <c>#</c>), a
/// section header, or anything the parser could not confidently interpret
/// as a key/value pair. Never modified by <see cref="IniDocument.WithUpdatedValues"/>.
/// </summary>
public sealed class IniRawLine(string text) : IniLine
{
    public string Text { get; } = text;

    public override string Render() => Text;
}

/// <summary>
/// A <c>[SectionName]</c> header line. Kept verbatim like
/// <see cref="IniRawLine"/>; <see cref="SectionName"/> is only used while
/// parsing, to know which section the following entries belong to.
/// </summary>
public sealed class IniSectionHeaderLine(string sectionName, string rawText) : IniLine
{
    public string SectionName { get; } = sectionName;

    public override string Render() => rawText;
}

/// <summary>
/// A <c>key=value</c> line. <see cref="RawKeyText"/> is everything before
/// the first <c>=</c> exactly as written (original spacing included), so
/// updating <see cref="Value"/> and re-rendering leaves the key and its
/// formatting untouched.
/// </summary>
/// <remarks>
/// Inline trailing comments after the value are not split out — the
/// remainder of the line after <c>=</c> is treated as the raw value as-is.
/// Game-settings INI files in practice use full-line comments, so this is
/// a deliberate simplification rather than an oversight.
/// VERIFY: confirm neither CS2 nor R6 INI-like files rely on inline
/// trailing comments on value lines.
/// </remarks>
public sealed class IniEntryLine(string section, string rawKeyText, string key, string value) : IniLine
{
    public string Section { get; } = section;

    public string RawKeyText { get; } = rawKeyText;

    public string Key { get; } = key;

    public string Value { get; } = value;

    public override string Render() => RawKeyText + "=" + Value;

    public IniEntryLine WithValue(string value) => new(Section, RawKeyText, Key, value);
}

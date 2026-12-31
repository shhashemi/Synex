namespace Synex.Core.Settings.KeyValues;

/// <summary>
/// One physical line of a parsed Valve KeyValues file (without its line
/// terminator). Every line is kept, even ones the parser only treats as
/// structure (braces, block headers) or does not understand, so a
/// document that is never edited renders back byte-for-byte identical to
/// its source (see <see cref="KeyValuesDocument"/>).
/// </summary>
public abstract class KvLine
{
    public abstract string Render();
}

/// <summary>
/// A line kept verbatim: blank lines, <c>//</c> comments, <c>{</c> /
/// <c>}</c> brace lines, block-header lines (a single quoted key followed
/// by a nested block), and anything the parser could not confidently
/// interpret as a <c>"key" "value"</c> pair. Never modified by
/// <see cref="KeyValuesDocument.WithUpdatedValues"/>.
/// </summary>
public sealed class KvRawLine(string text) : KvLine
{
    public string Text { get; } = text;

    public override string Render() => Text;
}

/// <summary>
/// A <c>"key"    "value"</c> line. <see cref="RawPrefix"/> is everything
/// up to and including the value's opening quote, and
/// <see cref="RawSuffix"/> is the closing quote plus the rest of the line
/// (e.g. a trailing comment), both exactly as written — so updating
/// <see cref="Value"/> and re-rendering leaves indentation, the key, the
/// spacing between tokens, and any trailing comment untouched.
/// </summary>
/// <remarks>
/// <see cref="Value"/> is the literal text between the quotes, not
/// unescaped — a value containing <c>\"</c> round-trips as those two
/// characters rather than a decoded quote. VERIFY: confirm CS2's vcfg
/// files never rely on escaped quotes inside values (bindings, convars
/// and resolutions are simple unquoted-looking tokens in practice).
/// </remarks>
public sealed class KvEntryLine(IReadOnlyList<string> path, string rawPrefix, string value, string rawSuffix) : KvLine
{
    /// <summary>Full path of this entry, including any enclosing block keys.</summary>
    public IReadOnlyList<string> Path { get; } = path;

    public string RawPrefix { get; } = rawPrefix;

    public string Value { get; } = value;

    public string RawSuffix { get; } = rawSuffix;

    public override string Render() => RawPrefix + Value + RawSuffix;

    public KvEntryLine WithValue(string value) => new(Path, RawPrefix, value, RawSuffix);
}

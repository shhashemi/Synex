using System.Collections.Immutable;

namespace Synex.Core.Settings.KeyValues;

/// <summary>
/// A parsed Valve KeyValues-style file (used by CS2's
/// <c>cs2_user_keys_*.vcfg</c>, <c>cs2_user_convars_*.vcfg</c>,
/// <c>cs2_machine_convars.vcfg</c> and <c>cs2_video.txt</c>), kept as an
/// ordered list of <see cref="KvLine"/>s so it can be written back
/// unchanged except for the specific values the caller chose to update.
/// </summary>
/// <remarks>
/// This parser assumes the common, machine-written layout: one token or
/// brace per line, consistent indentation, <c>//</c> line comments. It
/// does not implement the full generic KeyValues grammar (tokens spanning
/// lines, <c>/* */</c> block comments, conditional <c>[$WIN32]</c>
/// suffixes) — anything that does not match the simple shape is kept as
/// an opaque raw line rather than rejected, so unusual input is never
/// lost, just not editable at that spot.
/// VERIFY: confirm real CS2 vcfg/txt files match this one-token-per-line
/// shape (adjust after step C1's probe output if not).
/// </remarks>
public sealed class KeyValuesDocument
{
    public DocumentKind Kind { get; }

    public ImmutableArray<KvLine> Lines { get; }

    private readonly string _newLine;
    private readonly bool _trailingNewLine;

    private KeyValuesDocument(DocumentKind kind, ImmutableArray<KvLine> lines, string newLine, bool trailingNewLine)
    {
        Kind = kind;
        Lines = lines;
        _newLine = newLine;
        _trailingNewLine = trailingNewLine;
    }

    public static KeyValuesDocument Parse(DocumentKind kind, string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var newLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var trailingNewLine = text.Length > 0 && text.EndsWith(newLine, StringComparison.Ordinal);

        var rawLines = text.Length == 0
            ? []
            : text.Split(newLine);

        if (trailingNewLine)
        {
            rawLines = rawLines[..^1];
        }

        var lines = ImmutableArray.CreateBuilder<KvLine>(rawLines.Length);
        var pathStack = new List<string>();
        string? pendingKey = null;

        foreach (var rawLine in rawLines)
        {
            var trimmed = rawLine.Trim();

            if (trimmed.Length == 0 || trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                lines.Add(new KvRawLine(rawLine));
                continue;
            }

            if (trimmed == "{")
            {
                if (pendingKey is null)
                {
                    // A brace with no preceding single-token key line: keep
                    // as an opaque raw line rather than guessing a scope.
                    lines.Add(new KvRawLine(rawLine));
                    continue;
                }

                pathStack.Add(pendingKey);
                pendingKey = null;
                lines.Add(new KvRawLine(rawLine));
                continue;
            }

            if (trimmed == "}")
            {
                if (pathStack.Count > 0)
                {
                    pathStack.RemoveAt(pathStack.Count - 1);
                }

                lines.Add(new KvRawLine(rawLine));
                continue;
            }

            var tokens = FindQuotedTokens(rawLine, maxTokens: 2);

            if (tokens.Count == 2)
            {
                var (keyStart, keyEnd) = tokens[0];
                var (valueStart, valueEnd) = tokens[1];

                var key = rawLine[(keyStart + 1)..keyEnd];
                var path = new List<string>(pathStack.Count + 1);
                path.AddRange(pathStack);
                path.Add(key);

                var prefix = rawLine[..(valueStart + 1)];
                var value = rawLine[(valueStart + 1)..valueEnd];
                var suffix = rawLine[valueEnd..];

                lines.Add(new KvEntryLine(path, prefix, value, suffix));
                pendingKey = null;
                continue;
            }

            if (tokens.Count == 1)
            {
                var (keyStart, keyEnd) = tokens[0];
                var remainder = rawLine[(keyEnd + 1)..];

                if (remainder.Trim().Length == 0 || remainder.TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    pendingKey = rawLine[(keyStart + 1)..keyEnd];
                    lines.Add(new KvRawLine(rawLine));
                    continue;
                }
            }

            // Did not match a recognizable shape: preserve verbatim.
            lines.Add(new KvRawLine(rawLine));
            pendingKey = null;
        }

        return new KeyValuesDocument(kind, lines.ToImmutable(), newLine, trailingNewLine);
    }

    /// <summary>
    /// Finds up to <paramref name="maxTokens"/> quoted-string spans at the
    /// start of the line (skipping leading whitespace between them).
    /// Stops as soon as a non-quote character is found where a token was
    /// expected, an unterminated quote is hit, or the cap is reached.
    /// Each returned tuple is the index of the opening and closing quote
    /// characters themselves. Honors backslash-escaping inside the quotes
    /// (an escaped character, including an escaped quote, does not end
    /// the token).
    /// </summary>
    private static List<(int Start, int End)> FindQuotedTokens(string line, int maxTokens)
    {
        var results = new List<(int Start, int End)>(maxTokens);
        var i = 0;

        while (i < line.Length && results.Count < maxTokens)
        {
            while (i < line.Length && char.IsWhiteSpace(line[i]))
            {
                i++;
            }

            if (i >= line.Length || line[i] != '"')
            {
                break;
            }

            var start = i;
            i++;
            var closed = false;

            while (i < line.Length)
            {
                if (line[i] == '\\' && i + 1 < line.Length)
                {
                    i += 2;
                    continue;
                }

                if (line[i] == '"')
                {
                    closed = true;
                    break;
                }

                i++;
            }

            if (!closed)
            {
                break;
            }

            results.Add((start, i));
            i++;
        }

        return results;
    }

    /// <summary>Renders this document back to text.</summary>
    public string Render()
    {
        var body = string.Join(_newLine, Lines.Select(line => line.Render()));
        return _trailingNewLine ? body + _newLine : body;
    }

    /// <summary>
    /// Projects this document into the format-neutral <see cref="SettingsDocument"/>
    /// view. If a path appears more than once (malformed input), the last
    /// occurrence wins, matching <see cref="Ini.IniDocument.ToSettingsDocument"/>'s
    /// tolerance for duplicates.
    /// </summary>
    public SettingsDocument ToSettingsDocument()
    {
        var valueByPath = new Dictionary<SettingPath, string>();
        var pathOrder = new List<SettingPath>();

        foreach (var line in Lines)
        {
            if (line is not KvEntryLine entry)
            {
                continue;
            }

            var path = new SettingPath(entry.Path);

            if (!valueByPath.ContainsKey(path))
            {
                pathOrder.Add(path);
            }

            valueByPath[path] = entry.Value;
        }

        var entries = pathOrder.Select(path => new SettingEntry(Kind, path, valueByPath[path]));
        return SettingsDocument.Create(Kind, entries);
    }

    /// <summary>
    /// Returns a copy of this document with the given settings' values
    /// replaced, by stable id. Everything else — comments, blank lines,
    /// braces, block headers, unrelated entries, and entries whose id is
    /// not present in <paramref name="newValuesById"/> — is left exactly
    /// as it was. Ids not found in this document are ignored.
    /// </summary>
    public KeyValuesDocument WithUpdatedValues(IReadOnlyDictionary<SettingId, string> newValuesById)
    {
        ArgumentNullException.ThrowIfNull(newValuesById);

        var updatedLines = Lines.Select(line =>
        {
            if (line is not KvEntryLine entry)
            {
                return line;
            }

            var id = SettingId.Create(Kind, new SettingPath(entry.Path));
            return newValuesById.TryGetValue(id, out var newValue)
                ? (KvLine)entry.WithValue(newValue)
                : line;
        });

        return new KeyValuesDocument(Kind, updatedLines.ToImmutableArray(), _newLine, _trailingNewLine);
    }

    /// <summary>Returns a copy without the entry lines matching <paramref name="shouldRemove"/> (path, raw value).</summary>
    public KeyValuesDocument WithoutEntries(Func<SettingPath, string, bool> shouldRemove)
    {
        ArgumentNullException.ThrowIfNull(shouldRemove);

        var kept = Lines.Where(line => line is not KvEntryLine entry || !shouldRemove(new SettingPath(entry.Path), entry.Value));

        return new KeyValuesDocument(Kind, kept.ToImmutableArray(), _newLine, _trailingNewLine);
    }
}

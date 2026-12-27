using System.Collections.Immutable;

namespace Synex.Core.Settings.Ini;

/// <summary>
/// A parsed INI-style file (used by R6's <c>GameSettings.ini</c>), kept as
/// an ordered list of <see cref="IniLine"/>s so it can be written back
/// unchanged except for the specific values the caller chose to update —
/// comments, blank lines, section headers, key spacing and unknown lines
/// all survive a parse/render round trip untouched.
/// </summary>
public sealed class IniDocument
{
    /// <summary>Path segment used for keys that appear before any <c>[Section]</c> header.</summary>
    public const string GlobalSection = "_global";

    public DocumentKind Kind { get; }

    public ImmutableArray<IniLine> Lines { get; }

    private readonly string _newLine;
    private readonly bool _trailingNewLine;

    private IniDocument(DocumentKind kind, ImmutableArray<IniLine> lines, string newLine, bool trailingNewLine)
    {
        Kind = kind;
        Lines = lines;
        _newLine = newLine;
        _trailingNewLine = trailingNewLine;
    }

    /// <summary>
    /// Parses INI text into a document. Tolerant by design: a line that is
    /// not blank, not a comment, not a section header and not a
    /// recognizable <c>key=value</c> pair is kept as-is rather than
    /// rejected, so nothing is ever lost.
    /// </summary>
    public static IniDocument Parse(DocumentKind kind, string text)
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

        var lines = ImmutableArray.CreateBuilder<IniLine>(rawLines.Length);
        var currentSection = GlobalSection;

        foreach (var rawLine in rawLines)
        {
            var trimmed = rawLine.Trim();

            if (trimmed.Length == 0 || trimmed.StartsWith(';') || trimmed.StartsWith('#'))
            {
                lines.Add(new IniRawLine(rawLine));
                continue;
            }

            if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
            {
                currentSection = trimmed[1..^1].Trim();
                lines.Add(new IniSectionHeaderLine(currentSection, rawLine));
                continue;
            }

            var separatorIndex = rawLine.IndexOf('=');

            if (separatorIndex < 0)
            {
                lines.Add(new IniRawLine(rawLine));
                continue;
            }

            var rawKeyText = rawLine[..separatorIndex];
            var key = rawKeyText.Trim();
            var value = rawLine[(separatorIndex + 1)..];

            if (key.Length == 0)
            {
                lines.Add(new IniRawLine(rawLine));
                continue;
            }

            lines.Add(new IniEntryLine(currentSection, rawKeyText, key, value));
        }

        return new IniDocument(kind, lines.ToImmutable(), newLine, trailingNewLine);
    }

    /// <summary>Renders this document back to text.</summary>
    public string Render()
    {
        var body = string.Join(_newLine, Lines.Select(line => line.Render()));
        return _trailingNewLine ? body + _newLine : body;
    }

    /// <summary>
    /// Projects this document into the format-neutral <see cref="SettingsDocument"/>
    /// view used by classification, diffing and apply-planning. If a key
    /// appears more than once under the same section (malformed input),
    /// the last occurrence wins, matching typical INI reader behavior.
    /// </summary>
    public SettingsDocument ToSettingsDocument()
    {
        var valueByPath = new Dictionary<SettingPath, string>();
        var pathOrder = new List<SettingPath>();

        foreach (var line in Lines)
        {
            if (line is not IniEntryLine entry)
            {
                continue;
            }

            var path = new SettingPath(entry.Section, entry.Key);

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
    /// section headers, key spacing, unrelated entries, and entries whose
    /// id is not present in <paramref name="newValuesById"/> — is left
    /// exactly as it was. Ids not found in this document are ignored,
    /// since a caller applying a selection across several documents is
    /// expected to pass ids for all of them at once.
    /// </summary>
    public IniDocument WithUpdatedValues(IReadOnlyDictionary<SettingId, string> newValuesById)
    {
        ArgumentNullException.ThrowIfNull(newValuesById);

        var updatedLines = Lines.Select(line =>
        {
            if (line is not IniEntryLine entry)
            {
                return line;
            }

            var id = SettingId.Create(Kind, new SettingPath(entry.Section, entry.Key));
            return newValuesById.TryGetValue(id, out var newValue)
                ? (IniLine)entry.WithValue(newValue)
                : line;
        });

        return new IniDocument(Kind, updatedLines.ToImmutableArray(), _newLine, _trailingNewLine);
    }

    /// <summary>Returns a copy without the entry lines matching <paramref name="shouldRemove"/> (path, raw value).</summary>
    public IniDocument WithoutEntries(Func<SettingPath, string, bool> shouldRemove)
    {
        ArgumentNullException.ThrowIfNull(shouldRemove);

        var kept = Lines.Where(line => line is not IniEntryLine entry || !shouldRemove(new SettingPath(entry.Section, entry.Key), entry.Value));

        return new IniDocument(Kind, kept.ToImmutableArray(), _newLine, _trailingNewLine);
    }
}

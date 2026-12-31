using System.Collections.Immutable;

namespace Synex.Core.Settings;

/// <summary>
/// The location of a single setting inside a parsed document, as an
/// ordered list of segments. For a flat INI file this is typically
/// <c>[section, key]</c>; for nested Valve KeyValues it is the full chain
/// of block names down to the leaf key.
/// </summary>
/// <remarks>
/// Segment comparison is ordinal (case-sensitive) — config key casing is
/// treated as significant, matching the source files exactly, rather than
/// guessed at here.
/// </remarks>
public readonly struct SettingPath : IEquatable<SettingPath>
{
    public ImmutableArray<string> Segments { get; }

    public SettingPath(IEnumerable<string> segments)
    {
        var array = segments as ImmutableArray<string>? ?? segments.ToImmutableArray();

        if (array.IsDefaultOrEmpty)
        {
            throw new ArgumentException("A setting path needs at least one segment.", nameof(segments));
        }

        if (array.Any(string.IsNullOrEmpty))
        {
            throw new ArgumentException("A setting path cannot contain an empty segment.", nameof(segments));
        }

        Segments = array;
    }

    public SettingPath(params string[] segments)
        : this((IEnumerable<string>)segments)
    {
    }

    /// <summary>
    /// Parses a path previously produced by <see cref="ToString"/>, i.e.
    /// segments joined by <paramref name="separator"/>.
    /// </summary>
    public static SettingPath Parse(string text, char separator = '.')
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Path text cannot be null or whitespace.", nameof(text));
        }

        return new SettingPath(text.Split(separator));
    }

    public SettingPath Append(string segment) => new(Segments.Add(segment));

    public bool Equals(SettingPath other) => Segments.SequenceEqual(other.Segments, StringComparer.Ordinal);

    public override bool Equals(object? obj) => obj is SettingPath other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var segment in Segments)
        {
            hash.Add(segment, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }

    public override string ToString() => string.Join(".", Segments);

    public static bool operator ==(SettingPath left, SettingPath right) => left.Equals(right);

    public static bool operator !=(SettingPath left, SettingPath right) => !left.Equals(right);
}

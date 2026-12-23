namespace Synex.Core.Settings;

/// <summary>
/// A stable, human-readable identifier for one logical setting, derived
/// deterministically from its <see cref="DocumentKind"/> and
/// <see cref="SettingPath"/>. The same logical setting always gets the
/// same id regardless of key ordering in the source file, so the catalog
/// (B5), selection tree (B6) and apply planner (B7) can refer to it
/// reliably across parses, accounts and machines.
/// </summary>
public readonly struct SettingId : IEquatable<SettingId>
{
    public string Value { get; }

    private SettingId(string value) => Value = value;

    public static SettingId Create(DocumentKind documentKind, SettingPath path) => new($"{documentKind}::{path}");

    /// <summary>
    /// Reconstructs a <see cref="SettingId"/> from a value previously
    /// obtained from <see cref="Value"/> (e.g. loaded back from a
    /// persisted selection, step B6). The id is opaque at this level — no
    /// attempt is made to re-parse or validate it as a document kind and
    /// path — so equality with the original is preserved either way.
    /// </summary>
    public static SettingId FromValue(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Setting id value cannot be null or whitespace.", nameof(value));
        }

        return new SettingId(value);
    }

    public bool Equals(SettingId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is SettingId other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public override string ToString() => Value;

    public static bool operator ==(SettingId left, SettingId right) => left.Equals(right);

    public static bool operator !=(SettingId left, SettingId right) => !left.Equals(right);
}

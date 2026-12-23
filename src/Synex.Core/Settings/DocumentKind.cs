namespace Synex.Core.Settings;

/// <summary>
/// Identifies the role of a settings file within a game, independent of
/// any particular user account or file path on disk — e.g.
/// <c>"cs2.user_keys"</c> or <c>"r6.game_settings"</c>. Game definitions
/// (step B4) declare which <see cref="DocumentKind"/> values exist for a
/// game and where each one lives on disk.
/// </summary>
/// <remarks>
/// Convention: lowercase, dot-separated, starting with the game id (e.g.
/// <c>"{gameId}.{role}"</c>). Not enforced here — enforcement of the
/// allowed-game/role vocabulary belongs to the game-definition loader
/// (step B4), which knows the full set of valid games and roles.
/// </remarks>
public readonly struct DocumentKind : IEquatable<DocumentKind>
{
    public string Value { get; }

    public DocumentKind(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Document kind cannot be null or whitespace.", nameof(value));
        }

        Value = value;
    }

    public bool Equals(DocumentKind other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is DocumentKind other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public override string ToString() => Value;

    public static bool operator ==(DocumentKind left, DocumentKind right) => left.Equals(right);

    public static bool operator !=(DocumentKind left, DocumentKind right) => !left.Equals(right);
}

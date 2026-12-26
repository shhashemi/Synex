using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Synex.Core.Profiles;

/// <summary>
/// Strips personal identifiers out of a profile's raw file text before it
/// is shared (6-digit code, step F5/G4): Steam/Ubisoft account ids,
/// filesystem paths that embed a Windows or Linux username, and any other
/// literal identifier the caller already knows about (a real account
/// name, display name, etc.).
/// </summary>
/// <remarks>
/// Scope note / VERIFY: <c>Synex.Core</c> has no OS-specific knowledge of
/// "the current account name" — that is the client's job (step C2) to
/// supply, via <paramref name="knownIdentifiers"/> on each sanitize call.
/// What this class recognizes on its own is limited to identifier
/// *shapes* that are safe to assume are never meant to be user-facing
/// text: SteamID64 numbers, GUIDs (which covers Ubisoft account ids), and
/// the username segment of a <c>...\Users\&lt;name&gt;\...</c> or
/// <c>/home/&lt;name&gt;/...</c> path. Revisit once real CS2/R6 samples
/// are available (C1/C3/C4) in case a game stores an identifier in some
/// other shape this does not catch.
/// </remarks>
public static partial class ProfileSanitizer
{
    private const string Redacted = "[REDACTED]";

    [GeneratedRegex(@"\b7656119\d{10}\b")]
    private static partial Regex SteamId64Pattern();

    [GeneratedRegex(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b")]
    private static partial Regex GuidPattern();

    [GeneratedRegex(@"([\\/][Uu]sers[\\/])([^\\/""]+)")]
    private static partial Regex WindowsUserPathPattern();

    [GeneratedRegex(@"(/home/)([^/""]+)")]
    private static partial Regex UnixHomePathPattern();

    [GeneratedRegex(@"([\\/]userdata[\\/])\d+", RegexOptions.IgnoreCase)]
    private static partial Regex SteamUserDataPathPattern();

    /// <summary>
    /// Redacts known identifier shapes (SteamID64, GUID, Steam userdata
    /// account folders, Windows/Linux home-folder usernames) and, in addition, any literal string in
    /// <paramref name="knownIdentifiers"/> found anywhere in the text.
    /// Safe to call on text with nothing to redact — returns it unchanged.
    /// </summary>
    public static string Sanitize(string rawText, IEnumerable<string>? knownIdentifiers = null)
    {
        ArgumentNullException.ThrowIfNull(rawText);

        var result = rawText;

        if (knownIdentifiers is not null)
        {
            result = RedactKnownIdentifiers(result, knownIdentifiers);
        }

        result = SteamId64Pattern().Replace(result, Redacted);
        result = GuidPattern().Replace(result, Redacted);
        result = WindowsUserPathPattern().Replace(result, $"$1{Redacted}");
        result = UnixHomePathPattern().Replace(result, $"$1{Redacted}");
        result = SteamUserDataPathPattern().Replace(result, $"$1{Redacted}");

        return result;
    }

    /// <summary>
    /// Replaces every literal occurrence of each identifier with a
    /// redaction marker. Identifiers are matched longest-first, so a
    /// shorter identifier that happens to be a substring of a longer one
    /// never leaves a partial fragment behind.
    /// </summary>
    public static string RedactKnownIdentifiers(string text, IEnumerable<string> knownIdentifiers)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(knownIdentifiers);

        var result = text;

        foreach (var identifier in knownIdentifiers
                     .Where(identifier => !string.IsNullOrEmpty(identifier))
                     .Distinct(StringComparer.Ordinal)
                     .OrderByDescending(identifier => identifier.Length))
        {
            result = result.Replace(identifier, Redacted, StringComparison.Ordinal);
        }

        return result;
    }

    /// <summary>Applies <see cref="Sanitize"/> to every document's raw text, returning a new, sanitized profile.</summary>
    public static GameProfile SanitizeProfile(GameProfile profile, DateTimeOffset updatedAtUtc, IEnumerable<string>? knownIdentifiers = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var knownIdentifierList = knownIdentifiers?.ToImmutableArray();

        var sanitizedDocuments = profile.Documents.Select(document =>
            new ProfileDocument(document.Kind, Sanitize(document.RawText, knownIdentifierList)));

        return profile.WithDocuments(sanitizedDocuments, updatedAtUtc);
    }
}

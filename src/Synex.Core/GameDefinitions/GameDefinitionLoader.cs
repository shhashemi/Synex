using System.Text.Json;
using System.Text.Json.Serialization;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.GameDefinitions;

/// <summary>
/// Parses a game definition's JSON, then validates it against the schema
/// rules and the allowed-root path safety check described in
/// docs/SPEC.md: a definition can only select a known root family
/// (<see cref="KnownRootKind"/>) and a safe relative path under it — never
/// an arbitrary or absolute path — so a tampered definition can never
/// make the client write somewhere else.
/// </summary>
/// <remarks>
/// Signature verification (Ed25519/ECDSA, step F6) happens before this
/// loader ever sees the JSON; this class only deals with the content
/// being well-formed and safe to act on.
/// </remarks>
public static class GameDefinitionLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Parses and validates a definition, throwing if either step fails.</summary>
    /// <exception cref="GameDefinitionValidationException">
    /// The JSON is malformed, or the definition fails one or more checks.
    /// </exception>
    public static GameDefinition LoadAndValidate(string json)
    {
        GameDefinition? definition;

        try
        {
            definition = JsonSerializer.Deserialize<GameDefinition>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new GameDefinitionValidationException([$"Invalid JSON: {ex.Message}"]);
        }

        if (definition is null)
        {
            throw new GameDefinitionValidationException(["Definition JSON deserialized to null."]);
        }

        var errors = Validate(definition).ToList();

        if (errors.Count > 0)
        {
            throw new GameDefinitionValidationException(errors);
        }

        return definition;
    }

    /// <summary>
    /// Validates an already-parsed definition, returning every problem
    /// found (empty if none). Does not throw.
    /// </summary>
    public static IReadOnlyList<string> Validate(GameDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var errors = new List<string>();

        if (!IsValidGameId(definition.GameId))
        {
            errors.Add($"GameId '{definition.GameId}' must be lowercase letters, digits or underscores, starting with a letter.");
        }

        if (string.IsNullOrWhiteSpace(definition.DisplayName))
        {
            errors.Add("DisplayName must not be empty.");
        }

        if (definition.DefinitionVersion < 1)
        {
            errors.Add($"DefinitionVersion must be 1 or greater, was {definition.DefinitionVersion}.");
        }

        foreach (var launcher in definition.LaunchersToClose)
        {
            if (string.IsNullOrWhiteSpace(launcher.ProcessName))
            {
                errors.Add("A launcher entry has an empty ProcessName.");
            }
        }

        if (definition.Files.Count == 0)
        {
            errors.Add("A game definition must declare at least one file.");
        }

        var seenDocumentKinds = new HashSet<string>(StringComparer.Ordinal);
        var expectedPrefix = $"{definition.GameId}.";

        foreach (var file in definition.Files)
        {
            if (string.IsNullOrWhiteSpace(file.DocumentKind))
            {
                errors.Add("A file entry has an empty DocumentKind.");
                continue;
            }

            if (!file.DocumentKind.StartsWith(expectedPrefix, StringComparison.Ordinal))
            {
                errors.Add($"File DocumentKind '{file.DocumentKind}' must start with '{expectedPrefix}'.");
            }

            if (!seenDocumentKinds.Add(file.DocumentKind))
            {
                errors.Add($"Duplicate file DocumentKind '{file.DocumentKind}'.");
            }

            if (!IsSafeRelativePath(file.RelativePath, out var pathError))
            {
                errors.Add($"File '{file.DocumentKind}' has an unsafe RelativePath '{file.RelativePath}': {pathError}");
            }
        }

        return errors;
    }

    private static bool IsValidGameId(string? gameId)
    {
        if (string.IsNullOrEmpty(gameId))
        {
            return false;
        }

        if (!char.IsAsciiLetterLower(gameId[0]))
        {
            return false;
        }

        return gameId.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_');
    }

    /// <summary>
    /// The allowed-root path safety check: a relative path is safe only
    /// if it stays strictly inside whatever root it is later resolved
    /// against. Rejects anything rooted/absolute, any drive letter, any
    /// backslash (the schema requires forward slashes so the same JSON
    /// means the same thing on every OS), and any <c>.</c>/<c>..</c> or
    /// empty segment.
    /// </summary>
    public static bool IsSafeRelativePath(string? relativePath, out string? error)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            error = "path is empty.";
            return false;
        }

        if (relativePath.Contains('\\'))
        {
            error = "path must use '/' separators, not '\\'.";
            return false;
        }

        if (relativePath.StartsWith('/'))
        {
            error = "path must not be rooted (must not start with '/').";
            return false;
        }

        if (relativePath.Length >= 2 && char.IsAsciiLetter(relativePath[0]) && relativePath[1] == ':')
        {
            error = "path must not contain a drive letter.";
            return false;
        }

        foreach (var segment in relativePath.Split('/'))
        {
            if (segment.Length == 0)
            {
                error = "path must not contain empty segments ('//' or a trailing '/').";
                return false;
            }

            if (segment == "." || segment == "..")
            {
                error = "path must not contain '.' or '..' segments.";
                return false;
            }
        }

        error = null;
        return true;
    }
}

namespace Synex.Core.GameDefinitions;

/// <summary>
/// Thrown by <see cref="GameDefinitionLoader"/> when a definition's JSON
/// is malformed, or is well-formed JSON but fails one or more schema or
/// safety checks. <see cref="Errors"/> lists every problem found, not just
/// the first, so a bad definition can be fixed in one pass.
/// </summary>
public sealed class GameDefinitionValidationException(IReadOnlyList<string> errors)
    : Exception(BuildMessage(errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;

    private static string BuildMessage(IReadOnlyList<string> errors) =>
        $"Game definition is invalid ({errors.Count} issue(s)): {string.Join("; ", errors)}";
}

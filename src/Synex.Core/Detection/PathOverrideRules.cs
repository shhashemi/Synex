namespace Synex.Core.Detection;

/// <summary>Checks folders the user types to replace automatic detection.</summary>
public static class PathOverrideRules
{
    /// <summary>
    /// Blank input means "detect automatically" (a null path). Otherwise the
    /// input must be a fully qualified, existing folder.
    /// </summary>
    public static bool TryNormalize(string? input, out string? path)
    {
        path = null;
        var text = input?.Trim().Trim('"');

        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        if (!Path.IsPathFullyQualified(text) || !Directory.Exists(text))
        {
            return false;
        }

        path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(text));
        return true;
    }
}

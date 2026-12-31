using System.Security;
using Synex.Core.Settings;
using Synex.Core.Settings.KeyValues;

namespace Synex.Core.Detection;

/// <summary>
/// Finds games across every Steam library folder. Only reads files; where
/// Steam itself is installed is the caller's job (registry).
/// </summary>
public static class SteamLibraries
{
    public const int Cs2AppId = 730;

    /// <summary>VERIFY: Steam app id of Rainbow Six Siege.</summary>
    public const int R6AppId = 359550;

    // VERIFY: folder names used only when a library has no app manifest.
    public const string Cs2FolderName = "Counter-Strike Global Offensive";
    public const string R6FolderName = "Tom Clancy's Rainbow Six Siege";

    /// <summary>
    /// Extracts the library paths from <c>libraryfolders.vdf</c>, in both
    /// the current (<c>"0" { "path" ... }</c>) and old (<c>"1" "path"</c>)
    /// layouts.
    /// </summary>
    public static IReadOnlyList<string> ParseLibraryPaths(string vdfText)
    {
        return ParseEntries(vdfText)
            .Where(entry =>
                (entry.Path.Count == 3 && IsNumber(entry.Path[1]) && IsKey(entry.Path[2], "path"))
                || (entry.Path.Count == 2 && IsNumber(entry.Path[1])))
            .Select(entry => Unescape(entry.Value))
            .Where(path => path.Length > 0)
            .ToList();
    }

    /// <summary>
    /// Returns the <c>installdir</c> of an <c>appmanifest_*.acf</c>, or null
    /// if it is missing or is not a plain folder name.
    /// </summary>
    public static string? ParseInstallDirName(string acfText)
    {
        var entry = ParseEntries(acfText)
            .FirstOrDefault(line => line.Path.Count == 2 && IsKey(line.Path[1], "installdir"));

        if (entry is null)
        {
            return null;
        }

        var name = Unescape(entry.Value);

        return name.Length == 0 || name is "." or ".." || name.IndexOfAny(['/', '\\', ':']) >= 0
            ? null
            : name;
    }

    /// <summary>The main Steam folder plus every existing library it lists.</summary>
    public static IReadOnlyList<string> FindLibraries(string steamPath)
    {
        var libraries = new List<string> { steamPath };

        foreach (var folder in new[] { "steamapps", "config" })
        {
            var text = TryReadText(Path.Combine(steamPath, folder, "libraryfolders.vdf"));

            if (text is not null)
            {
                libraries.AddRange(ParseLibraryPaths(text));
            }
        }

        return libraries
            .Where(path => Path.IsPathFullyQualified(path) && Directory.Exists(path))
            .Select(path => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Every install folder of an app: the one named by its manifest, or
    /// <paramref name="fallbackFolderName"/> under <c>steamapps/common</c>
    /// for libraries without a usable manifest.
    /// </summary>
    public static IReadOnlyList<string> FindInstallFolders(
        IEnumerable<string> libraries, int appId, string fallbackFolderName)
    {
        var results = new List<string>();

        foreach (var library in libraries)
        {
            var steamApps = Path.Combine(library, "steamapps");
            var manifest = TryReadText(Path.Combine(steamApps, $"appmanifest_{appId}.acf"));
            var name = (manifest is null ? null : ParseInstallDirName(manifest)) ?? fallbackFolderName;
            var folder = Path.Combine(steamApps, "common", name);

            if (Directory.Exists(folder))
            {
                results.Add(folder);
            }
        }

        return results;
    }

    private static IEnumerable<KvEntryLine> ParseEntries(string text) =>
        KeyValuesDocument.Parse(new DocumentKind("steam.metadata"), text).Lines.OfType<KvEntryLine>();

    private static bool IsNumber(string key) => key.Length > 0 && key.All(char.IsAsciiDigit);

    private static bool IsKey(string key, string expected) =>
        string.Equals(key, expected, StringComparison.OrdinalIgnoreCase);

    // The KeyValues parser keeps values as written; Steam doubles backslashes.
    private static string Unescape(string value) => value.Replace(@"\\", @"\", StringComparison.Ordinal);

    private static string? TryReadText(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return null;
        }
    }
}

using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Core.Settings.Ini;
using Synex.Core.Settings.KeyValues;

namespace Synex.Probe;

/// <summary>
/// A matched settings file, with everything the report needs to print —
/// its path already redacted so nothing personal leaves the machine.
/// </summary>
public sealed record ProbeFileResult(string SanitizedPath, long SizeBytes, IReadOnlyList<string> KeyPaths, string? ReadError);

/// <summary>
/// Scans a handful of likely install locations for CS2/R6 settings files
/// by filename, and reports their structure (sanitized path, size, and
/// the setting key names found inside — never the values) so a real
/// install's layout can be checked against the assumptions in
/// docs/SPEC.md before C3/C4 build the real game definitions.
/// </summary>
/// <remarks>
/// Deliberately does not use the Windows registry or any OS-specific API
/// to find Steam/Ubisoft accounts — that discovery belongs to step C2.
/// This is a quick, standalone diagnostic: it only checks conventional
/// default install folders. VERIFY: if a game is installed somewhere
/// non-default, this tool will find nothing for it; re-run after C2 adds
/// registry-based discovery to the client.
/// </remarks>
public static class ProbeScanner
{
    private static readonly string[] Cs2FileNamePatterns =
    [
        "cs2_user_keys_*.vcfg",
        "cs2_user_convars_*.vcfg",
        "cs2_machine_convars.vcfg",
        "cs2_video.txt",
    ];

    private static readonly string[] R6FileNamePatterns = ["GameSettings.ini"];

    private const int MaxRecursionDepth = 12;

    /// <summary>
    /// Candidate Steam "userdata" folders (where per-account CS2 config
    /// lives) — not the whole Steam install, which also holds multi-GB
    /// game installs under steamapps/common that there is no reason to
    /// walk for this scan.
    /// </summary>
    public static IEnumerable<string> GetCs2CandidateRoots()
    {
        var steamRoots = new[]
        {
            CombineIfNotEmpty(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"),
            CombineIfNotEmpty(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"),
            CombineIfNotEmpty(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".steam", "steam"),
            CombineIfNotEmpty(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "Steam"),
            CombineIfNotEmpty(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "Steam"),
        };

        return steamRoots
            .Where(root => root is not null)
            .Select(root => Path.Combine(root!, "userdata"))
            .Where(Directory.Exists);
    }

    /// <summary>Candidate Documents folder for R6's per-account settings.</summary>
    public static IEnumerable<string> GetR6CandidateRoots()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var root = CombineIfNotEmpty(documents, "My Games", "Rainbow Six - Siege");
        return root is not null && Directory.Exists(root) ? [root] : [];
    }

    private static string? CombineIfNotEmpty(string? basePath, params string[] segments) =>
        string.IsNullOrEmpty(basePath) ? null : Path.Combine([basePath, .. segments]);

    /// <summary>Recursively finds files under <paramref name="roots"/> whose name matches one of <paramref name="fileNamePatterns"/>.</summary>
    public static List<string> FindMatchingFiles(IEnumerable<string> roots, IReadOnlyList<string> fileNamePatterns)
    {
        var results = new List<string>();

        foreach (var root in roots)
        {
            WalkDirectory(root, fileNamePatterns, depth: 0, results);
        }

        return results;
    }

    private static void WalkDirectory(string directory, IReadOnlyList<string> fileNamePatterns, int depth, List<string> results)
    {
        if (depth > MaxRecursionDepth)
        {
            return;
        }

        IEnumerable<string> files;
        IEnumerable<string> subdirectories;

        try
        {
            files = Directory.EnumerateFiles(directory);
            subdirectories = Directory.EnumerateDirectories(directory);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return;
        }

        foreach (var file in files)
        {
            var name = Path.GetFileName(file);

            if (fileNamePatterns.Any(pattern => MatchesWildcard(name, pattern)))
            {
                results.Add(file);
            }
        }

        foreach (var subdirectory in subdirectories)
        {
            WalkDirectory(subdirectory, fileNamePatterns, depth + 1, results);
        }
    }

    private static bool MatchesWildcard(string fileName, string pattern)
    {
        var regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace(@"\*", ".*") + "$";
        return System.Text.RegularExpressions.Regex.IsMatch(fileName, regexPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    /// <summary>Reads and inspects one matched file, redacting its path and never including setting values.</summary>
    public static ProbeFileResult Inspect(string fullPath)
    {
        var sanitizedPath = ProfileSanitizer.Sanitize(fullPath);

        long size;

        try
        {
            size = new FileInfo(fullPath).Length;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return new ProbeFileResult(sanitizedPath, 0, [], "could not read file metadata (access denied or I/O error)");
        }

        string text;

        try
        {
            text = File.ReadAllText(fullPath);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return new ProbeFileResult(sanitizedPath, size, [], "could not read file contents (access denied or I/O error)");
        }

        try
        {
            var kind = new DocumentKind("probe.scan");
            var isIni = fullPath.EndsWith(".ini", StringComparison.OrdinalIgnoreCase);

            var settingsDocument = isIni
                ? IniDocument.Parse(kind, text).ToSettingsDocument()
                : KeyValuesDocument.Parse(kind, text).ToSettingsDocument();

            var keyPaths = settingsDocument.Entries.Select(entry => entry.Path.ToString()).ToList();
            return new ProbeFileResult(sanitizedPath, size, keyPaths, null);
        }
        catch (Exception)
        {
            return new ProbeFileResult(sanitizedPath, size, [], "could not parse file structure");
        }
    }

    /// <summary>Scans every known candidate root and returns the full redacted report as text.</summary>
    public static string BuildReport()
    {
        var writer = new StringWriter();

        writer.WriteLine("Synex.Probe redacted structure report");
        writer.WriteLine("This report contains file names (with account ids/usernames redacted),");
        writer.WriteLine("file sizes, and setting key names only — never setting values. Safe to share.");
        writer.WriteLine();

        WriteGameSection(writer, "Counter-Strike 2 (cs2)", GetCs2CandidateRoots(), Cs2FileNamePatterns);
        WriteGameSection(writer, "Rainbow Six Siege (r6)", GetR6CandidateRoots(), R6FileNamePatterns);

        return writer.ToString();
    }

    private static void WriteGameSection(StringWriter writer, string displayName, IEnumerable<string> roots, string[] fileNamePatterns)
    {
        writer.WriteLine($"== {displayName} ==");

        var rootList = roots.ToList();

        if (rootList.Count == 0)
        {
            writer.WriteLine("(no candidate install folder found)");
            writer.WriteLine();
            return;
        }

        var matchedFiles = FindMatchingFiles(rootList, fileNamePatterns);

        if (matchedFiles.Count == 0)
        {
            writer.WriteLine("(candidate folder found, but no matching settings files)");
            writer.WriteLine();
            return;
        }

        foreach (var file in matchedFiles)
        {
            var result = Inspect(file);

            writer.WriteLine($"- {result.SanitizedPath}");
            writer.WriteLine($"  size: {result.SizeBytes} bytes");

            if (result.ReadError is not null)
            {
                writer.WriteLine($"  [{result.ReadError}]");
            }
            else if (result.KeyPaths.Count == 0)
            {
                writer.WriteLine("  (no recognizable key/value entries)");
            }
            else
            {
                writer.WriteLine($"  keys ({result.KeyPaths.Count}): {string.Join(", ", result.KeyPaths)}");
            }
        }

        writer.WriteLine();
    }
}

using System.Globalization;
using Synex.Core.Detection;
using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Core.Settings.Ini;
using Synex.Core.Settings.KeyValues;
using Synex.Shared.GameDefinitions;

namespace Synex.Probe;

/// <summary>
/// A matched settings file, with everything the report needs to print —
/// its path already redacted so nothing personal leaves the machine.
/// </summary>
public sealed record ProbeFileResult(string SanitizedPath, long SizeBytes, IReadOnlyList<string> KeyPaths, string? ReadError);

/// <summary>
/// Finds the CS2/R6 install folders and settings files, and reports their
/// structure (redacted paths, sizes and setting key names, never values)
/// so the assumptions in docs/SPEC.md can be checked on a real machine.
/// </summary>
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

    // VERIFY: folder names used only when a library has no app manifest.
    private const string Cs2FolderName = "Counter-Strike Global Offensive";
    private const string R6FolderName = "Tom Clancy's Rainbow Six Siege";

    /// <summary>The override, else the registry, else a conventional default.</summary>
    private static string? FindSteamPath(string? overridePath)
    {
        if (overridePath is not null)
        {
            return Directory.Exists(overridePath) ? Path.GetFullPath(overridePath) : null;
        }

        var registryPath = InstallRegistry.FindSteamPath();

        if (registryPath is not null)
        {
            return registryPath;
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        return new[]
        {
            CombineIfNotEmpty(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"),
            CombineIfNotEmpty(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"),
            CombineIfNotEmpty(home, ".steam", "steam"),
            CombineIfNotEmpty(home, ".local", "share", "Steam"),
            CombineIfNotEmpty(home, "Library", "Application Support", "Steam"),
        }.FirstOrDefault(Directory.Exists);
    }

    private static string? CombineIfNotEmpty(string? basePath, params string[] segments) =>
        string.IsNullOrEmpty(basePath) ? null : Path.Combine([basePath, .. segments]);

    private static string Redact(string path)
    {
        var userName = Environment.UserName;

        // Very short names would blank out unrelated parts of the path.
        return ProfileSanitizer.Sanitize(path, userName.Length >= 3 ? [userName] : null);
    }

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
        var sanitizedPath = Redact(fullPath);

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

    /// <summary>Builds the full redacted report.</summary>
    public static string BuildReport(ProbeOptions options)
    {
        var writer = new StringWriter();

        writer.WriteLine("Synex.Probe redacted structure report");
        writer.WriteLine("Paths (account ids/usernames redacted), file sizes and setting key names only,");
        writer.WriteLine("never setting values. Please look it over before sharing.");
        writer.WriteLine();

        var steamPath = FindSteamPath(options.SteamPath);
        var libraries = steamPath is null ? [] : SteamLibraries.FindLibraries(steamPath);

        writer.WriteLine($"Main Steam folder: {(steamPath is null ? "(not found; try --steam-path)" : Redact(steamPath))}");

        foreach (var library in libraries)
        {
            writer.WriteLine($"Steam library: {Redact(library)}");
        }

        writer.WriteLine();
        writer.WriteLine("== Counter-Strike 2 (cs2) ==");
        WriteInstallFolders(
            writer,
            options.Cs2Path,
            SteamLibraries.FindInstallFolders(libraries, SteamLibraries.Cs2AppId, Cs2FolderName),
            "--cs2-path");
        WriteCs2Settings(writer, steamPath);

        writer.WriteLine("== Rainbow Six Siege (r6) ==");
        var r6Folders = SteamLibraries.FindInstallFolders(libraries, SteamLibraries.R6AppId, R6FolderName)
            .Concat(InstallRegistry.FindUbisoftR6Folders())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        WriteInstallFolders(writer, options.R6Path, r6Folders, "--r6-path");
        WriteR6Settings(writer);

        return writer.ToString();
    }

    private static void WriteInstallFolders(
        StringWriter writer, string? overridePath, IReadOnlyList<string> detected, string option)
    {
        writer.WriteLine("(a) Install folder:");

        var folders = overridePath is null ? detected : [overridePath];

        if (folders.Count == 0)
        {
            writer.WriteLine($"  (not found; try {option})");
        }

        foreach (var folder in folders)
        {
            var missing = Directory.Exists(folder) ? "" : " (folder does not exist)";
            writer.WriteLine($"  {Redact(folder)}{missing}");
        }
    }

    // CS2 settings live under the main Steam folder, not the game's library.
    private static void WriteCs2Settings(StringWriter writer, string? steamPath)
    {
        writer.WriteLine("(b) Settings location:");

        var userData = steamPath is null ? null : Path.Combine(steamPath, "userdata");

        var accounts = userData is null
            ? []
            : ListDirectories(userData)
                .Where(path => DetectionRules.IsAccountFolderName(KnownRootKind.SteamUserData, Path.GetFileName(path)))
                .Select(path => Path.Combine(path, SteamLibraries.Cs2AppId.ToString(CultureInfo.InvariantCulture)))
                .Where(Directory.Exists)
                .ToList();

        if (accounts.Count == 0)
        {
            writer.WriteLine("  (no Steam account with CS2 settings found)");
            writer.WriteLine();
            return;
        }

        foreach (var account in accounts)
        {
            var config = Path.Combine(account, "local", "cfg");
            var missing = Directory.Exists(config) ? "" : " (folder does not exist)";
            writer.WriteLine($"  {Redact(config)}{missing}");
        }

        WriteFiles(writer, FindMatchingFiles(accounts, Cs2FileNamePatterns));
    }

    private static void WriteR6Settings(StringWriter writer)
    {
        writer.WriteLine("(b) Settings location:");

        var root = CombineIfNotEmpty(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Rainbow Six - Siege");

        if (root is null || !Directory.Exists(root))
        {
            writer.WriteLine("  (not found)");
            writer.WriteLine();
            return;
        }

        writer.WriteLine($"  {Redact(root)}");
        WriteFiles(writer, FindMatchingFiles([root], R6FileNamePatterns));
    }

    private static List<string> ListDirectories(string parent)
    {
        try
        {
            return Directory.Exists(parent) ? [.. Directory.EnumerateDirectories(parent)] : [];
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return [];
        }
    }

    private static void WriteFiles(StringWriter writer, IReadOnlyList<string> files)
    {
        if (files.Count == 0)
        {
            writer.WriteLine("  (no matching settings files)");
        }

        foreach (var file in files)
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

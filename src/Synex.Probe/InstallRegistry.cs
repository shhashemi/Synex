using System.Runtime.Versioning;
using System.Security;
using Microsoft.Win32;

namespace Synex.Probe;

/// <summary>Registry lookups for where the launchers put things. Empty off Windows.</summary>
public static class InstallRegistry
{
    private const string UbisoftInstalls = @"SOFTWARE\Ubisoft\Launcher\Installs";

    public static string? FindSteamPath()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        return Read(RegistryHive.CurrentUser, RegistryView.Default, @"Software\Valve\Steam", "SteamPath")
            ?? Read(RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Valve\Steam", "InstallPath");
    }

    /// <summary>
    /// Ubisoft Connect install folders that hold Rainbow Six Siege. All
    /// entries are checked, so no game id is assumed.
    /// VERIFY: registry layout, folder name and executable name.
    /// </summary>
    public static IReadOnlyList<string> FindUbisoftR6Folders()
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        return ReadUbisoftInstallDirs()
            .Where(path => path.Contains("Rainbow Six Siege", StringComparison.OrdinalIgnoreCase)
                || File.Exists(Path.Combine(path, "RainbowSix.exe")))
            .ToList();
    }

    [SupportedOSPlatform("windows")]
    private static List<string> ReadUbisoftInstallDirs()
    {
        var results = new List<string>();

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
            using var installs = baseKey.OpenSubKey(UbisoftInstalls);

            foreach (var id in installs?.GetSubKeyNames() ?? [])
            {
                var path = Read(RegistryHive.LocalMachine, RegistryView.Registry32, $@"{UbisoftInstalls}\{id}", "InstallDir");

                if (path is not null)
                {
                    results.Add(path);
                }
            }
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            // Unreadable registry: report whatever was collected.
        }

        return results;
    }

    [SupportedOSPlatform("windows")]
    private static string? Read(RegistryHive hive, RegistryView view, string subKey, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey(subKey);

            if (key?.GetValue(valueName) is not string value || !Path.IsPathFullyQualified(value))
            {
                return null;
            }

            var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
            return Directory.Exists(path) ? path : null;
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }
}

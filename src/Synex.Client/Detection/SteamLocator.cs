using System.IO;
using System.Security;
using Microsoft.Win32;
using Synex.Core.Detection;

namespace Synex.Client.Detection;

/// <summary>Reads the Steam install folder from the Windows registry.</summary>
public sealed class SteamLocator : ISteamLocator
{
    public string? FindSteamPath()
    {
        // VERIFY: Steam writes SteamPath per user and InstallPath in the
        // 32-bit machine hive.
        return ReadExistingDirectory(RegistryHive.CurrentUser, RegistryView.Default, @"Software\Valve\Steam", "SteamPath")
            ?? ReadExistingDirectory(RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Valve\Steam", "InstallPath");
    }

    private static string? ReadExistingDirectory(RegistryHive hive, RegistryView view, string subKey, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey(subKey);

            if (key?.GetValue(valueName) is not string value || !Path.IsPathFullyQualified(value))
            {
                return null;
            }

            // SteamPath is stored with forward slashes; normalize it.
            var path = Path.GetFullPath(value);
            return Directory.Exists(path) ? path : null;
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }
}

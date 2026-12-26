using System.IO;
using System.Security;
using Microsoft.Win32;
using Synex.Core.Detection;

namespace Synex.Client.Detection;

/// <summary>
/// Finds CS2 and R6 in every Steam library, and R6 also among the Ubisoft
/// Connect installs.
/// </summary>
public sealed class GameInstallLocator(ISteamLocator steamLocator) : IGameInstallLocator
{
    private const string UbisoftInstalls = @"SOFTWARE\Ubisoft\Launcher\Installs";

    public IReadOnlyList<string> FindInstallFolders(string gameId) => gameId switch
    {
        "cs2" => FindInSteam(SteamLibraries.Cs2AppId, SteamLibraries.Cs2FolderName),
        "r6" => FindInSteam(SteamLibraries.R6AppId, SteamLibraries.R6FolderName)
            .Concat(ReadUbisoftInstallFolders().Where(DetectionRules.IsR6InstallFolder))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList(),
        _ => [],
    };

    private IReadOnlyList<string> FindInSteam(int appId, string fallbackFolderName)
    {
        var steamPath = steamLocator.FindSteamPath();

        return steamPath is null
            ? []
            : SteamLibraries.FindInstallFolders(SteamLibraries.FindLibraries(steamPath), appId, fallbackFolderName);
    }

    private static List<string> ReadUbisoftInstallFolders()
    {
        var results = new List<string>();

        try
        {
            // VERIFY: Ubisoft Connect registers installs in the 32-bit machine hive.
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
            using var installs = baseKey.OpenSubKey(UbisoftInstalls);

            foreach (var id in installs?.GetSubKeyNames() ?? [])
            {
                using var install = installs!.OpenSubKey(id);

                if (install?.GetValue("InstallDir") is string value && Path.IsPathFullyQualified(value))
                {
                    var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));

                    if (Directory.Exists(path))
                    {
                        results.Add(path);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            // Unreadable registry: keep whatever was collected.
        }

        return results;
    }
}

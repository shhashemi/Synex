using System.IO;

namespace Synex.Client.Services;

/// <summary>Folders Synex keeps its own data in.</summary>
public static class AppPaths
{
    /// <summary>Local, not roaming: backups contain this machine's paths.</summary>
    public static string Backups { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Synex",
        "backups");
}

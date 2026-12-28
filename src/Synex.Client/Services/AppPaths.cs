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

    /// <summary>The encrypted sign-in session; local, because DPAPI is per machine.</summary>
    public static string Session { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Synex",
        "session.bin");
}

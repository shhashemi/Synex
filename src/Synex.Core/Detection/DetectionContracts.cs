using Synex.Shared.GameDefinitions;

namespace Synex.Core.Detection;

/// <summary>One per-user account folder found on this machine.</summary>
/// <param name="Kind">The known root family the folder belongs to.</param>
/// <param name="AccountId">
/// The folder name (Steam account id or Ubisoft user id). Personal data:
/// never upload or log it.
/// </param>
/// <param name="RootPath">
/// Full local path that a definition's relative file paths resolve against.
/// </param>
public sealed record GameAccount(KnownRootKind Kind, string AccountId, string RootPath);

/// <summary>Finds the Steam installation folder.</summary>
public interface ISteamLocator
{
    /// <summary>Returns the Steam install folder, or null if it was not found.</summary>
    string? FindSteamPath();
}

/// <summary>Discovers the account folders for a known root family.</summary>
public interface IAccountDiscovery
{
    /// <summary>Returns the accounts found; empty if there are none or the folder is unreadable.</summary>
    IReadOnlyList<GameAccount> Discover(KnownRootKind kind);
}

/// <summary>Reports which launcher/game processes are running. It never closes them.</summary>
public interface IRunningProcessChecker
{
    /// <summary>Returns the subset of <paramref name="processes"/> that is currently running.</summary>
    IReadOnlyList<LauncherProcess> FindRunning(IEnumerable<LauncherProcess> processes);
}

/// <summary>Finds where a game is installed. Settings are located separately.</summary>
public interface IGameInstallLocator
{
    /// <summary>
    /// Returns every install folder found for a game id (<c>cs2</c>,
    /// <c>r6</c>); empty for unknown ids or if nothing was found.
    /// </summary>
    IReadOnlyList<string> FindInstallFolders(string gameId);
}

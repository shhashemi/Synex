using Synex.Shared.GameDefinitions;

namespace Synex.Core.Detection;

/// <summary>An account folder and whether any of the game's settings files are in it.</summary>
public sealed record ScannedAccount(GameAccount Account, bool HasSettings);

/// <summary>What was found on this machine for one game.</summary>
/// <param name="Definition">The scanned game.</param>
/// <param name="IsInstalled">Whether an install folder was found.</param>
/// <param name="Accounts">Accounts with settings first.</param>
public sealed record GameScanResult(
    GameDefinition Definition,
    bool IsInstalled,
    IReadOnlyList<ScannedAccount> Accounts);

/// <summary>Combines install and account detection for the game picker.</summary>
public sealed class GameScanner(IAccountDiscovery accounts, IGameInstallLocator installs)
{
    public GameScanResult Scan(GameDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var scanned = accounts.Discover(definition.AccountSource.Kind)
            .Select(account => new ScannedAccount(account, HasSettings(definition, account)))
            .OrderByDescending(item => item.HasSettings)
            .ToList();

        return new GameScanResult(definition, installs.FindInstallFolders(definition.GameId).Count > 0, scanned);
    }

    // Definitions are validated on load, so relative paths cannot leave the root.
    private static bool HasSettings(GameDefinition definition, GameAccount account) =>
        definition.Files.Any(file =>
            file.AllowedRoot == account.Kind
            && File.Exists(Path.Combine(account.RootPath, file.RelativePath)));
}

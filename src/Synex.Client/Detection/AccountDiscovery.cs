using System.IO;
using Synex.Client.Services;
using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;

namespace Synex.Client.Detection;

/// <summary>Lists the account folders under each known root family.</summary>
public sealed class AccountDiscovery(ISteamLocator steamLocator, PathOverrides overrides) : IAccountDiscovery
{
    public IReadOnlyList<GameAccount> Discover(KnownRootKind kind)
    {
        var parent = GetParentFolder(kind);

        if (parent is null || !Directory.Exists(parent))
        {
            return [];
        }

        try
        {
            return Directory.EnumerateDirectories(parent)
                .Select(path => new GameAccount(kind, Path.GetFileName(path), path))
                .Where(account => DetectionRules.IsAccountFolderName(kind, account.AccountId))
                .OrderBy(account => account.AccountId, StringComparer.Ordinal)
                .ToList();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return [];
        }
    }

    private string? GetParentFolder(KnownRootKind kind)
    {
        switch (kind)
        {
            case KnownRootKind.SteamUserData:
                var steamPath = steamLocator.FindSteamPath();
                return steamPath is null ? null : Path.Combine(steamPath, "userdata");

            case KnownRootKind.UbisoftR6Documents:
                if (overrides.R6DocumentsPath is { } chosen && Directory.Exists(chosen))
                {
                    return chosen;
                }

                // MyDocuments follows folder redirection (e.g. OneDrive).
                var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                return string.IsNullOrEmpty(documents)
                    ? null
                    : Path.Combine(documents, "My Games", "Rainbow Six - Siege");

            default:
                return null;
        }
    }
}

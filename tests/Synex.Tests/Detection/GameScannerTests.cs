using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Detection;

public sealed class GameScannerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("synex-scan-").FullName;

    [Fact]
    public void Scan_PutsAccountsWithSettingsFirst()
    {
        var empty = Account("1");
        var full = Account("2");
        Directory.CreateDirectory(Path.Combine(full.RootPath, "cfg"));
        File.WriteAllText(Path.Combine(full.RootPath, "cfg", "a.cfg"), string.Empty);
        var scanner = new GameScanner(new FakeAccounts(empty, full), new FakeInstalls("installed"));

        var result = scanner.Scan(Definition());

        Assert.True(result.IsInstalled);
        Assert.Equal(new[] { "2", "1" }, result.Accounts.Select(a => a.Account.AccountId));
        Assert.Equal(new[] { true, false }, result.Accounts.Select(a => a.HasSettings));
    }

    [Fact]
    public void Scan_ReportsMissingGame()
    {
        var scanner = new GameScanner(new FakeAccounts(), new FakeInstalls());

        var result = scanner.Scan(Definition());

        Assert.False(result.IsInstalled);
        Assert.Empty(result.Accounts);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private GameAccount Account(string id) => new(
        KnownRootKind.SteamUserData, id, Directory.CreateDirectory(Path.Combine(_root, id)).FullName);

    private static GameDefinition Definition() => new()
    {
        DefinitionVersion = 1,
        GameId = "cs2",
        DisplayName = "CS2",
        AccountSource = new AccountSourceDefinition { Kind = KnownRootKind.SteamUserData },
        Files =
        [
            new GameFileDefinition
            {
                DocumentKind = "cs2.a",
                StorageType = SettingsStorageType.KeyValues,
                AllowedRoot = KnownRootKind.SteamUserData,
                RelativePath = "cfg/a.cfg",
            },
        ],
    };

    private sealed class FakeAccounts(params GameAccount[] accounts) : IAccountDiscovery
    {
        public IReadOnlyList<GameAccount> Discover(KnownRootKind kind) => accounts;
    }

    private sealed class FakeInstalls(params string[] folders) : IGameInstallLocator
    {
        public IReadOnlyList<string> FindInstallFolders(string gameId) => folders;
    }
}

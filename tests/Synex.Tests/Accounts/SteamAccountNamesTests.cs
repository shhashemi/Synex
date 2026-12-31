using Synex.Core.Accounts;
using Synex.Core.Detection;
using Synex.Core.Settings.Apply;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Accounts;

public class SteamAccountNamesTests
{
    // Made-up sample in the layout of config/loginusers.vdf.
    private const string Sample = """
        "users"
        {
        	"76561198083722517"
        	{
        		"AccountName"		"login_name"
        		"PersonaName"		"The \"Best\" Player"
        		"MostRecent"		"1"
        	}
        	"76561197960265729"
        	{
        		"AccountName"		"second"
        		"PersonaName"		"بازیکن دوم"
        	}
        }
        """;

    [Fact]
    public void Shows_the_persona_name_of_a_local_account()
    {
        var files = new InMemoryFileSystem();
        files.Seed("steam/config/loginusers.vdf", Sample);
        var names = new SteamAccountNames(new FakeSteam("steam"), files).Read();

        var identity = AccountIdentity.From(KnownRootKind.SteamUserData, "123456789", names);

        Assert.Equal("The \"Best\" Player", identity.Title);
        Assert.Equal("123456789", identity.Subtitle);
        Assert.Equal("بازیکن دوم", AccountIdentity.From(KnownRootKind.SteamUserData, "1", names).Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("steam")]
    public void Missing_steam_or_file_gives_no_names(string? steamPath) =>
        Assert.Empty(new SteamAccountNames(new FakeSteam(steamPath), new InMemoryFileSystem()).Read());

    [Fact]
    public void Steam_names_are_not_used_for_other_accounts()
    {
        var names = new Dictionary<string, string> { ["76561198083722517"] = "Player" };

        var identity = AccountIdentity.From(KnownRootKind.UbisoftR6Documents, "123456789", names);

        Assert.Equal("123456789", identity.Title);
    }

    private sealed class FakeSteam(string? path) : ISteamLocator
    {
        public string? FindSteamPath() => path;
    }
}

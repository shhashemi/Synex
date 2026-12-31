using Synex.Core.Accounts;
using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Accounts;

public class AccountIdentityTests
{
    [Theory]
    [InlineData("1", "76561197960265729")]
    [InlineData("123456789", "76561198083722517")]
    [InlineData("4294967295", "76561202255233023")]
    public void Converts_steam_account_ids(string accountId, string expected) =>
        Assert.Equal(expected, AccountIdentity.ToSteamId64(accountId));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData(" 12")]
    [InlineData("4294967296")]
    [InlineData("anonymous")]
    public void Rejects_names_that_are_not_account_ids(string? accountId) =>
        Assert.Null(AccountIdentity.ToSteamId64(accountId));

    [Fact]
    public void Unknown_name_shows_the_id_alone()
    {
        var identity = AccountIdentity.From(Steam("123456789"), "  ");

        Assert.Equal("123456789", identity.Title);
        Assert.Null(identity.Subtitle);
        Assert.Equal("76561198083722517", identity.SecondaryId);
    }

    [Fact]
    public void Known_name_is_shown_over_the_id()
    {
        var identity = AccountIdentity.From(Steam("123456789"), " Player ");

        Assert.Equal("Player", identity.Title);
        Assert.Equal("123456789", identity.Subtitle);
    }

    [Fact]
    public void Ubisoft_accounts_have_no_secondary_id()
    {
        var account = new GameAccount(KnownRootKind.UbisoftR6Documents, "123456", "root");

        Assert.Null(AccountIdentity.From(account).SecondaryId);
    }

    private static GameAccount Steam(string id) => new(KnownRootKind.SteamUserData, id, "root");
}

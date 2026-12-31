using Synex.Core.Accounts;
using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Accounts;

public class AccountLookupPageTests
{
    private const string Id = "7e0f63df-a39b-44c5-8de0-d39a05926e77";

    [Fact]
    public void Ubisoft_account_has_a_profile_page()
    {
        var page = AccountLookupPage.For(new GameAccount(KnownRootKind.UbisoftR6Documents, Id, "root"));

        Assert.Equal($"https://r6.tracker.network/r6siege/profile/ubi/{Id}/overview", page?.AbsoluteUri);
    }

    [Theory]
    [InlineData(KnownRootKind.SteamUserData, Id)]
    [InlineData(KnownRootKind.UbisoftR6Documents, "../other")]
    [InlineData(KnownRootKind.UbisoftR6Documents, "123456")]
    public void Other_accounts_have_none(KnownRootKind kind, string accountId) =>
        Assert.Null(AccountLookupPage.For(new GameAccount(kind, accountId, "root")));
}

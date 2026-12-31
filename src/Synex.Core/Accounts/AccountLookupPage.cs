using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Accounts;

/// <summary>
/// The web page where the user can read an account's name themselves. Synex
/// only opens it in the browser: the site does not allow automated reading.
/// </summary>
public static class AccountLookupPage
{
    /// <summary>The tracker.network profile of a Ubisoft account, or null for other accounts.</summary>
    public static Uri? For(GameAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);

        // Parsing and re-formatting keeps anything but an id out of the address.
        return account.Kind == KnownRootKind.UbisoftR6Documents && Guid.TryParse(account.AccountId, out var id)
            ? new Uri($"https://r6.tracker.network/r6siege/profile/ubi/{id:D}/overview")
            : null;
    }
}

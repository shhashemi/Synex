using System.Globalization;
using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Accounts;

/// <summary>
/// How one account is shown to the user. All values are personal data: never
/// log them.
/// </summary>
/// <param name="AccountId">The account folder name.</param>
/// <param name="DisplayName">The account's name, or null while it is unknown.</param>
/// <param name="SecondaryId">SteamID64 for Steam accounts, otherwise null.</param>
public sealed record AccountIdentity(string AccountId, string? DisplayName, string? SecondaryId)
{
    // SteamID64 of account id 0 for an individual account in the public universe.
    private const ulong SteamId64Base = 76561197960265728UL;

    /// <summary>The main line: the name, or the id when the name is unknown.</summary>
    public string Title => DisplayName ?? AccountId;

    /// <summary>The dimmer line under it: the id, or null if the title already is the id.</summary>
    public string? Subtitle => DisplayName is null ? null : AccountId;

    /// <summary>Identity with the name from <paramref name="steamNames"/> (by SteamID64), if any.</summary>
    public static AccountIdentity From(
        KnownRootKind kind, string accountId, IReadOnlyDictionary<string, string> steamNames)
    {
        ArgumentNullException.ThrowIfNull(steamNames);

        var account = new GameAccount(kind, accountId, string.Empty);
        var steamId = From(account).SecondaryId;
        return From(account, steamId is null ? null : steamNames.GetValueOrDefault(steamId));
    }

    public static AccountIdentity From(GameAccount account, string? displayName = null)
    {
        ArgumentNullException.ThrowIfNull(account);

        return new AccountIdentity(
            account.AccountId,
            string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim(),
            account.Kind == KnownRootKind.SteamUserData ? ToSteamId64(account.AccountId) : null);
    }

    /// <summary>
    /// Converts a userdata folder name (32-bit Steam account id) to a SteamID64.
    /// Returns null if the name is not such an id.
    /// </summary>
    public static string? ToSteamId64(string? accountId) =>
        uint.TryParse(accountId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id != 0
            ? (SteamId64Base + id).ToString(CultureInfo.InvariantCulture)
            : null;
}

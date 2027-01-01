using System.Text.Json;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Accounts;

/// <summary>
/// Names the user gave to accounts, kept only on this machine. Contains
/// personal data: never log or upload it.
/// </summary>
public sealed class AccountNicknames(string directory)
{
    private readonly object _gate = new();

    private string FilePath => Path.Combine(directory, "account-nicknames.json");

    public string? Get(KnownRootKind kind, string accountId)
    {
        lock (_gate)
        {
            try
            {
                return Read().GetValueOrDefault(Key(kind, accountId));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// How to show an account: the user's nickname, else the name Steam knows
    /// (<paramref name="steamNames"/>, by SteamID64), else the id.
    /// </summary>
    public AccountIdentity Identify(
        KnownRootKind kind, string accountId, IReadOnlyDictionary<string, string> steamNames)
    {
        var identity = AccountIdentity.From(kind, accountId, steamNames);
        var nickname = Get(kind, accountId);
        return nickname is null ? identity : identity with { DisplayName = nickname };
    }

    /// <summary>Stores the nickname, or removes it if it is blank. False if it could not be saved.</summary>
    public bool Set(KnownRootKind kind, string accountId, string? nickname)
    {
        lock (_gate)
        {
            try
            {
                var names = Read();
                if (string.IsNullOrWhiteSpace(nickname))
                {
                    names.Remove(Key(kind, accountId));
                }
                else
                {
                    names[Key(kind, accountId)] = nickname.Trim();
                }

                Directory.CreateDirectory(directory);
                var temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(names));
                File.Move(temporary, FilePath, overwrite: true);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }

    private static string Key(KnownRootKind kind, string accountId) => $"{kind}:{accountId}";

    private Dictionary<string, string> Read()
    {
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or JsonException)
        {
            // Other read errors are not caught: saving then would drop the existing names.
            return [];
        }
    }
}

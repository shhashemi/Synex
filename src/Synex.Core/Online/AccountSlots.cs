using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Synex.Core.Online;

/// <summary>
/// Applies the plan's game-account limit on this computer, per game. The first
/// accounts used take the slots; one unused for <see cref="ReleaseAfter"/>
/// frees its slot. Account ids are personal data, so only hashes are stored.
/// </summary>
public sealed class AccountSlots(string path, TimeProvider time)
{
    public static readonly TimeSpan ReleaseAfter = TimeSpan.FromDays(30);

    private sealed record Slot(string Account, DateTimeOffset LastUsedUtc);

    /// <summary>True if the account may be used; claims a free slot for a new one.</summary>
    public bool TryUse(string gameId, string accountId, int maxAccounts)
    {
        ArgumentNullException.ThrowIfNull(gameId);
        ArgumentNullException.ThrowIfNull(accountId);

        var now = time.GetUtcNow();
        var games = Load();
        var slots = games.GetValueOrDefault(gameId) ?? [];
        slots.RemoveAll(s => now - s.LastUsedUtc >= ReleaseAfter);

        var account = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(accountId)));
        var index = slots.FindIndex(s => s.Account == account);
        if (index < 0)
        {
            index = slots.Count;
            if (index < maxAccounts)
            {
                slots.Add(new Slot(account, now));
            }
        }
        else if (index < maxAccounts)
        {
            slots[index] = new Slot(account, now);
        }

        // Slots beyond a lowered limit are not renewed, so they expire.
        games[gameId] = slots;
        Save(games);
        return index < maxAccounts;
    }

    private Dictionary<string, List<Slot>> Load()
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<Dictionary<string, List<Slot>>>(File.ReadAllText(path)) ?? []
                : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    private void Save(Dictionary<string, List<Slot>> games)
    {
        try
        {
            if (Path.GetDirectoryName(path) is { Length: > 0 } directory)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, JsonSerializer.Serialize(games));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A locked file must not block the user; the slot is claimed next time.
        }
    }
}

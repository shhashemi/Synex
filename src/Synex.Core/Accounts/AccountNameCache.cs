using System.Text.Json;

namespace Synex.Core.Accounts;

/// <summary>
/// Names looked up online, kept on this machine. Found names live longer than
/// "no such account" answers. Contains personal data: never log it.
/// </summary>
public sealed class AccountNameCache(string directory, TimeProvider time)
{
    public static readonly TimeSpan FoundLifetime = TimeSpan.FromDays(7);
    public static readonly TimeSpan MissingLifetime = TimeSpan.FromDays(1);

    private readonly object _gate = new();

    private sealed record Entry(string? Name, DateTimeOffset StoredAtUtc);

    private string FilePath => Path.Combine(directory, "account-names.json");

    /// <summary>True if a fresh answer exists; <paramref name="name"/> is null for "no such account".</summary>
    public bool TryGet(string key, out string? name)
    {
        lock (_gate)
        {
            name = null;
            if (!Read().TryGetValue(key, out var entry)
                || time.GetUtcNow() - entry.StoredAtUtc >= (entry.Name is null ? MissingLifetime : FoundLifetime))
            {
                return false;
            }

            name = entry.Name;
            return true;
        }
    }

    public void Set(string key, string? name)
    {
        lock (_gate)
        {
            var entries = Read();
            entries[key] = new Entry(name, time.GetUtcNow());

            try
            {
                Directory.CreateDirectory(directory);
                var temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(entries));
                File.Move(temporary, FilePath, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Only a cache: the name is looked up again next time.
            }
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            try
            {
                File.Delete(FilePath);
            }
            catch (DirectoryNotFoundException)
            {
                // Nothing was ever cached.
            }
        }
    }

    private Dictionary<string, Entry> Read()
    {
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }
}

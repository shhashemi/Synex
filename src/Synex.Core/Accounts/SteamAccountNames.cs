using Synex.Core.Detection;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Synex.Core.Settings.KeyValues;

namespace Synex.Core.Accounts;

/// <summary>
/// Persona names of the accounts that have signed in to Steam on this machine,
/// read from <c>config/loginusers.vdf</c>. Nothing leaves the machine. Names
/// are personal data: never log them.
/// VERIFY: the layout is "users" → SteamID64 → "PersonaName"; check against a real file.
/// </summary>
public sealed class SteamAccountNames(ISteamLocator steam, IFileSystem files)
{
    /// <summary>Names by SteamID64; empty if Steam or the file cannot be read.</summary>
    public IReadOnlyDictionary<string, string> Read()
    {
        try
        {
            var root = steam.FindSteamPath();
            if (root is null)
            {
                return Parse(string.Empty);
            }

            var path = files.CombinePath(root, "config", "loginusers.vdf");
            return Parse(files.FileExists(path) ? files.ReadAllText(path) : string.Empty);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Parse(string.Empty);
        }
    }

    internal static IReadOnlyDictionary<string, string> Parse(string text)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var document = KeyValuesDocument.Parse(new DocumentKind("steam.loginusers"), text);

        foreach (var entry in document.Lines.OfType<KvEntryLine>())
        {
            if (entry.Path is [var section, var steamId, var key]
                && section.Equals("users", StringComparison.OrdinalIgnoreCase)
                && key.Equals("PersonaName", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(entry.Value))
            {
                names[steamId] = Unescape(entry.Value);
            }
        }

        return names;
    }

    // KeyValuesDocument keeps values as written; a backslash escapes the next character.
    private static string Unescape(string value)
    {
        var result = new System.Text.StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length && value[i + 1] is '\\' or '"')
            {
                i++;
            }

            result.Append(value[i]);
        }

        return result.ToString();
    }
}

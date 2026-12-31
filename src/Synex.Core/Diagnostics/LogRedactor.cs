using System.Text.RegularExpressions;

namespace Synex.Core.Diagnostics;

/// <summary>
/// Removes personal data from log text: the user's profile folder (it holds
/// the Windows user name), Ubisoft account folder names (GUIDs) and Steam
/// account folder names under <c>userdata</c>. Exception messages often quote
/// full paths, so every log line goes through this.
/// </summary>
public static partial class LogRedactor
{
    private const string Id = "<id>";

    public static string Redact(string text, string? userProfilePath)
    {
        ArgumentNullException.ThrowIfNull(text);

        var profile = userProfilePath?.TrimEnd('\\', '/');
        if (!string.IsNullOrEmpty(profile))
        {
            // Either separator; the lookahead keeps "Users\Al" from matching "Users\Alice".
            var parts = profile.Split('\\', '/').Select(Regex.Escape);
            var pattern = string.Join(@"[\\/]", parts) + @"(?=$|[\\/'""\s.,:;)\]])";
            text = Regex.Replace(text, pattern, "%USERPROFILE%", RegexOptions.IgnoreCase);
        }

        text = SteamAccountFolder().Replace(text, "${prefix}" + Id);

        return AccountGuid().Replace(text, Id);
    }

    [GeneratedRegex(@"(?<prefix>\buserdata[\\/])[0-9]+", RegexOptions.IgnoreCase)]
    private static partial Regex SteamAccountFolder();

    [GeneratedRegex(@"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}", RegexOptions.IgnoreCase)]
    private static partial Regex AccountGuid();
}

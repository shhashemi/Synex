using Synex.Core.Settings;

namespace Synex.Core.Profiles;

/// <summary>Decides whether a setting is listed in a definition's <c>privateSettings</c>.</summary>
public static class PrivateSettingRules
{
    public static bool IsPrivate(SettingPath path, IEnumerable<string> privateSettings)
    {
        ArgumentNullException.ThrowIfNull(privateSettings);

        // CS2 convar keys may carry a "$<number>" suffix (docs/PROBE-FINDINGS.md).
        var text = path.ToString();
        var marker = text.LastIndexOf('$');
        if (marker > 0 && text[(marker + 1)..].All(char.IsAsciiDigit))
        {
            text = text[..marker];
        }

        return privateSettings.Contains(text, StringComparer.OrdinalIgnoreCase);
    }
}

using System.Globalization;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.Detection;

/// <summary>
/// The OS-independent rules behind detection, kept here so they can be
/// unit tested without Windows.
/// </summary>
public static class DetectionRules
{
    private const string ExecutableSuffix = ".exe";

    /// <summary>
    /// Whether a folder name is a plausible account id for the given root
    /// family. VERIFY: Steam userdata folders are the non-zero 32-bit
    /// account id; R6 folders are the Ubisoft user id in GUID form.
    /// </summary>
    public static bool IsAccountFolderName(KnownRootKind kind, string folderName) => kind switch
    {
        KnownRootKind.SteamUserData =>
            uint.TryParse(folderName, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id != 0,
        KnownRootKind.UbisoftR6Documents => Guid.TryParseExact(folderName, "D", out _),
        _ => false,
    };

    /// <summary>
    /// Whether a Ubisoft Connect install folder holds Rainbow Six Siege.
    /// VERIFY: folder name and executable name.
    /// </summary>
    public static bool IsR6InstallFolder(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        return path.Contains("Rainbow Six Siege", StringComparison.OrdinalIgnoreCase)
            || File.Exists(Path.Combine(path, "RainbowSix.exe"));
    }

    /// <summary>
    /// Turns an executable name (<c>steam.exe</c>) into the form the
    /// Windows process list is queried with (<c>steam</c>).
    /// </summary>
    public static string ToProcessQueryName(string processName)
    {
        ArgumentNullException.ThrowIfNull(processName);

        var name = processName.Trim();

        return name.EndsWith(ExecutableSuffix, StringComparison.OrdinalIgnoreCase)
            ? name[..^ExecutableSuffix.Length]
            : name;
    }
}

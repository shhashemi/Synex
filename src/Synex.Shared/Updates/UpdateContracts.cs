namespace Synex.Shared.Updates;

/// <summary>Routes of the update API, shared by server and client.</summary>
public static class UpdateRoutes
{
    /// <summary>Returns <see cref="ClientVersionPolicy"/>.</summary>
    public const string VersionPolicy = "/api/updates/version";

    /// <summary>Base path of the Velopack release feed and packages.</summary>
    public const string Feed = "/updates";
}

/// <summary>Clients older than <paramref name="MinimumVersion"/> must update before going online.</summary>
public sealed record ClientVersionPolicy(string MinimumVersion);

public static class ClientVersion
{
    /// <summary>
    /// Parses "major.minor.patch", ignoring a SemVer pre-release or build suffix,
    /// so "1.2.0-beta.1" counts as 1.2.0.
    /// </summary>
    public static bool TryParse(string? text, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var core = text.Trim().Split('-', '+')[0];
        if (core.Split('.').Length != 3 || !Version.TryParse(core, out var parsed))
        {
            return false;
        }

        version = parsed;
        return true;
    }
}

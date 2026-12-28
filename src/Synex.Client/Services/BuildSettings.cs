using System.Reflection;

namespace Synex.Client.Services;

/// <summary>
/// Deployment values: an environment variable (development) wins over what the
/// release build embedded as assembly metadata (scripts/build-release.ps1).
/// A desktop OAuth client "secret" ships with the app by design; it is kept
/// out of git, not out of the binary.
/// </summary>
public static class BuildSettings
{
    public static string? ServerUrl => Get("SYNEX_SERVER_URL");

    public static string? GoogleClientId => Get("SYNEX_GOOGLE_CLIENT_ID");

    public static string? GoogleClientSecret => Get("SYNEX_GOOGLE_CLIENT_SECRET");

    private static string? Get(string name)
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(name);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        var embedded = typeof(BuildSettings).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == name)?.Value;

        return string.IsNullOrWhiteSpace(embedded) ? null : embedded;
    }
}

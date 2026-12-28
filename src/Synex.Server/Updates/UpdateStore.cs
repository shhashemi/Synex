using System.Text.RegularExpressions;
using Synex.Shared.Updates;

namespace Synex.Server.Updates;

/// <summary>A release file that may be downloaded.</summary>
public sealed record UpdateFile(string FullPath, string ContentType, bool IsFeed);

/// <summary>
/// Read-only access to the flat folder produced by "vpk pack" (VERIFY: the
/// Velopack file names, once H2 produces real releases).
/// </summary>
public sealed partial class UpdateStore(IConfiguration configuration, string contentRoot)
{
    private const string DefaultMinimumVersion = "0.0.0";

    private readonly string _directory = Path.GetFullPath(
        configuration["Updates:Directory"] is { Length: > 0 } directory ? directory : "updates",
        contentRoot);

    /// <summary>
    /// Read on every call, so editing appsettings takes effect without a restart.
    /// Null means the configured value is invalid.
    /// </summary>
    public ClientVersionPolicy? GetVersionPolicy()
    {
        var configured = configuration["Updates:MinimumVersion"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            return new ClientVersionPolicy(DefaultMinimumVersion);
        }

        return ClientVersion.TryParse(configured, out var version)
            ? new ClientVersionPolicy(version.ToString(3))
            : null;
    }

    /// <summary>Returns null for unknown, disallowed or missing files.</summary>
    public UpdateFile? Find(string fileName)
    {
        // The name pattern has no separators, so it cannot leave the folder.
        if (!SafeName().IsMatch(fileName))
        {
            return null;
        }

        var isFeed = FeedName().IsMatch(fileName);
        var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".json" when isFeed => "application/json",
            ".nupkg" or ".exe" => "application/octet-stream",
            ".zip" => "application/zip",
            _ => isFeed ? "text/plain" : null,
        };
        if (contentType is null)
        {
            return null;
        }

        var fullPath = Path.Combine(_directory, fileName);
        return File.Exists(fullPath) ? new UpdateFile(fullPath, contentType, isFeed) : null;
    }

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9._+-]{0,127}\z")]
    private static partial Regex SafeName();

    // releases.win.json, assets.win.json and the legacy RELEASES[-channel].
    [GeneratedRegex(@"\A((releases|assets)\.[A-Za-z0-9-]+\.json|RELEASES(-[A-Za-z0-9-]+)?)\z")]
    private static partial Regex FeedName();
}

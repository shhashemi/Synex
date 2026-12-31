namespace Synex.Core.Online;

/// <summary>Chooses the server the client talks to.</summary>
public static class ServerAddress
{
    /// <summary>VERIFY: placeholder until the production domain exists.</summary>
    public const string Default = "https://synex.example.com/";

    /// <summary>
    /// Accepts an override only over HTTPS, or plain HTTP on this machine for
    /// development; anything else falls back to <see cref="Default"/>.
    /// </summary>
    public static Uri Resolve(string? overrideUrl)
    {
        if (Uri.TryCreate(overrideUrl?.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
        {
            // Without the trailing slash a path prefix would be dropped.
            return uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");
        }

        return new Uri(Default);
    }
}

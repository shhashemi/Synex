using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Synex.Core.Online;

namespace Synex.Client.Services;

/// <summary>
/// Stores the session encrypted with Windows DPAPI for the current user. If the
/// disk fails, the session still works until the app closes.
/// </summary>
public sealed class DpapiTokenStore(ILogger<DpapiTokenStore> logger) : ITokenStore
{
    private readonly object _gate = new();
    private AuthTokens? _cached;
    private bool _loaded;

    public Task<AuthTokens?> LoadAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (!_loaded)
            {
                _cached = Read();
                _loaded = true;
            }

            return Task.FromResult(_cached);
        }
    }

    public Task SaveAsync(AuthTokens tokens, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _cached = tokens;
            _loaded = true;
            try
            {
                var encrypted = ProtectedData.Protect(
                    JsonSerializer.SerializeToUtf8Bytes(tokens), null, DataProtectionScope.CurrentUser);
                Directory.CreateDirectory(Path.GetDirectoryName(AppPaths.Session)!);
                var temporary = AppPaths.Session + ".tmp";
                File.WriteAllBytes(temporary, encrypted);
                File.Move(temporary, AppPaths.Session, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
            {
                logger.LogWarning(ex, "Could not save the session.");
            }
        }

        return Task.CompletedTask;
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _cached = null;
            _loaded = true;
            try
            {
                File.Delete(AppPaths.Session);
            }
            catch (DirectoryNotFoundException)
            {
                // Nothing was ever saved.
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Could not delete the saved session.");
            }
        }

        return Task.CompletedTask;
    }

    private AuthTokens? Read()
    {
        try
        {
            if (!File.Exists(AppPaths.Session))
            {
                return null;
            }

            var data = ProtectedData.Unprotect(
                File.ReadAllBytes(AppPaths.Session), null, DataProtectionScope.CurrentUser);
            var tokens = JsonSerializer.Deserialize<AuthTokens>(data);
            return tokens is { AccessToken: not null, RefreshToken: not null } ? tokens : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            logger.LogWarning(ex, "Could not read the saved session; signed out.");
            return null;
        }
    }
}

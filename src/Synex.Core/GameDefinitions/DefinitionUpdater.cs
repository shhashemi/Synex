using System.Security.Cryptography;
using System.Text.Json;
using Synex.Core.Online;
using Synex.Core.Settings.Apply;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.GameDefinitions;

/// <summary>
/// Downloads newer signed definitions (F6) into a local cache and chooses, per
/// game, between the cached and the bundled one. A cached file is verified on
/// every load and is used only if newer than the bundled definition. Without a
/// public key nothing is downloaded or trusted.
/// </summary>
/// <remarks>Only games the client already ships with are updated.</remarks>
public sealed class DefinitionUpdater(string cacheDirectory, IFileSystem fileSystem, string? publicKeyPem)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>The bundled definitions, each replaced by a newer verified cached one if there is one.</summary>
    public IReadOnlyList<GameDefinition> Resolve(IReadOnlyList<GameDefinition> bundled)
    {
        ArgumentNullException.ThrowIfNull(bundled);

        using var key = ImportKey();
        return key is null ? bundled : bundled.Select(d => Newest(d, key)).ToList();
    }

    /// <summary>
    /// Fetches what the server has that is newer than what this computer has.
    /// Returns the number of definitions saved; they apply at the next
    /// <see cref="Resolve"/>. Network and file failures are skipped.
    /// </summary>
    public async Task<int> UpdateAsync(
        IReadOnlyList<GameDefinition> bundled, SynexApiClient api, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bundled);
        ArgumentNullException.ThrowIfNull(api);

        using var key = ImportKey();
        if (key is null)
        {
            return 0;
        }

        var published = await api.GetPublicAsync<List<DefinitionVersionInfo>>("api/definitions", cancellationToken);
        if (published.Value is null)
        {
            return 0;
        }

        var saved = 0;

        foreach (var current in Resolve(bundled))
        {
            if (!published.Value.Any(p => p.GameId == current.GameId && p.DefinitionVersion > current.DefinitionVersion))
            {
                continue;
            }

            // The game id comes from the bundled definition, never from the server.
            var response = await api.GetPublicAsync<SignedDefinition>(
                $"api/definitions/{current.GameId}", cancellationToken);
            if (response.Value is { } signed && IsNewer(signed, current, key) is not null && TrySave(current.GameId, signed))
            {
                saved++;
            }
        }

        return saved;
    }

    private static GameDefinition? IsNewer(SignedDefinition signed, GameDefinition current, ECDsa key) =>
        DefinitionSignature.Verify(signed, key) is { } definition
            && definition.GameId == current.GameId
            && definition.DefinitionVersion > current.DefinitionVersion
                ? definition
                : null;

    private GameDefinition Newest(GameDefinition bundled, ECDsa key)
    {
        try
        {
            var path = PathFor(bundled.GameId);
            if (fileSystem.FileExists(path)
                && JsonSerializer.Deserialize<SignedDefinition>(fileSystem.ReadAllText(path), JsonOptions) is { } signed)
            {
                return IsNewer(signed, bundled, key) ?? bundled;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // A damaged cache must never stop the app; the bundled one is used.
        }

        return bundled;
    }

    private bool TrySave(string gameId, SignedDefinition signed)
    {
        try
        {
            fileSystem.CreateDirectory(cacheDirectory);

            var path = PathFor(gameId);
            var tempPath = $"{path}.synex-tmp-{Guid.NewGuid():N}";
            fileSystem.WriteAllText(tempPath, JsonSerializer.Serialize(signed, JsonOptions));
            fileSystem.Move(tempPath, path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private string PathFor(string gameId) => fileSystem.CombinePath(cacheDirectory, gameId + ".signed.json");

    // ImportFromPem also accepts private keys, which must never ship with the client.
    private ECDsa? ImportKey()
    {
        if (publicKeyPem is null || !publicKeyPem.Contains("BEGIN PUBLIC KEY", StringComparison.Ordinal))
        {
            return null;
        }

        var key = ECDsa.Create();
        try
        {
            key.ImportFromPem(publicKeyPem);
            return key;
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException)
        {
            key.Dispose();
            return null;
        }
    }
}

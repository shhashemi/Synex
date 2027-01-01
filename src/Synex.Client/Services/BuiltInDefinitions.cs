using System.IO;
using Synex.Core.GameDefinitions;
using Synex.Core.Online;
using Synex.Core.Settings.Catalog;
using Synex.Shared.GameDefinitions;

namespace Synex.Client.Services;

/// <summary>
/// The game definitions in use: those embedded in the client
/// (data/definitions), replaced by newer signed downloads. A download takes
/// effect at the next start, so definitions never change under an open screen.
/// </summary>
public sealed class BuiltInDefinitions
{
    private const string Prefix = "Definitions.";

    private readonly DefinitionUpdater _updater;
    private readonly Lazy<IReadOnlyList<GameDefinition>> _bundled = new(Load);
    private readonly Lazy<IReadOnlyList<GameDefinition>> _all;

    public BuiltInDefinitions(DefinitionUpdater updater)
    {
        _updater = updater;
        _all = new(() => KeepBundledNames(_updater.Resolve(_bundled.Value), _bundled.Value));
    }

    public IReadOnlyList<GameDefinition> All => _all.Value;

    /// <summary>Downloads newer definitions; returns how many were saved.</summary>
    public Task<int> UpdateAsync(SynexApiClient api, CancellationToken cancellationToken = default) =>
        _updater.UpdateAsync(_bundled.Value, api, cancellationToken);

    /// <summary>The key that verifies downloads; null until it is added (docs/ASSETS.md).</summary>
    public static string? LoadPublicKey()
    {
        using var stream = typeof(BuiltInDefinitions).Assembly.GetManifestResourceStream("Keys.definitions.public.pem");
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>The embedded Persian catalog (data/catalog); empty if the game has none.</summary>
    public SettingsCatalog GetCatalog(string gameId)
    {
        using var stream = typeof(BuiltInDefinitions).Assembly.GetManifestResourceStream($"Catalog.{gameId}.json");
        if (stream is null)
        {
            return SettingsCatalog.Empty;
        }

        using var reader = new StreamReader(stream);
        return SettingsCatalogLoader.Load(reader.ReadToEnd());
    }

    // A downloaded definition published before the names became English must not bring the old ones back.
    private static IReadOnlyList<GameDefinition> KeepBundledNames(
        IReadOnlyList<GameDefinition> resolved, IReadOnlyList<GameDefinition> bundled)
    {
        foreach (var definition in resolved)
        {
            var own = bundled.FirstOrDefault(b => b.GameId == definition.GameId);
            if (own is null)
            {
                continue;
            }

            definition.DisplayName = own.DisplayName;
            foreach (var process in definition.LaunchersToClose)
            {
                process.DisplayName = own.LaunchersToClose
                    .FirstOrDefault(p => string.Equals(p.ProcessName, process.ProcessName, StringComparison.OrdinalIgnoreCase))
                    ?.DisplayName ?? process.DisplayName;
            }
        }

        return resolved;
    }

    private static IReadOnlyList<GameDefinition> Load()
    {
        var assembly = typeof(BuiltInDefinitions).Assembly;

        return assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(name =>
            {
                using var stream = assembly.GetManifestResourceStream(name)!;
                using var reader = new StreamReader(stream);
                return GameDefinitionLoader.LoadAndValidate(reader.ReadToEnd());
            })
            .ToList();
    }
}

using System.IO;
using Synex.Core.GameDefinitions;
using Synex.Core.Settings.Catalog;
using Synex.Shared.GameDefinitions;

namespace Synex.Client.Services;

/// <summary>
/// The game definitions embedded in the client (data/definitions). Signed
/// updates from the server arrive in step F6.
/// </summary>
public sealed class BuiltInDefinitions
{
    private const string Prefix = "Definitions.";

    private readonly Lazy<IReadOnlyList<GameDefinition>> _all = new(Load);

    public IReadOnlyList<GameDefinition> All => _all.Value;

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

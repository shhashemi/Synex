using System.IO;
using Synex.Core.GameDefinitions;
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

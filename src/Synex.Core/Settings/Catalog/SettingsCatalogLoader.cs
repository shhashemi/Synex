using System.Text.Json;
using System.Text.Json.Serialization;

namespace Synex.Core.Settings.Catalog;

/// <summary>
/// Loads a game's catalog JSON (<c>data/catalog</c>). Paths are lists of
/// segments because key names such as <c>.</c> contain the separator.
/// </summary>
public static class SettingsCatalogLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    /// <summary>Parses a catalog.</summary>
    /// <exception cref="InvalidDataException">The JSON or one of its entries is invalid.</exception>
    public static SettingsCatalog Load(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        try
        {
            var file = JsonSerializer.Deserialize<CatalogFile>(json, JsonOptions)
                ?? throw new InvalidDataException("Catalog JSON deserialized to null.");

            return SettingsCatalog.Create(file.Entries.Select(entry => ToCatalogEntry(file.GameId, entry)));
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            throw new InvalidDataException($"Invalid catalog: {ex.Message}", ex);
        }
    }

    private static CatalogEntry ToCatalogEntry(string gameId, CatalogFileEntry entry)
    {
        if (!entry.DocumentKind.StartsWith($"{gameId}.", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"DocumentKind '{entry.DocumentKind}' does not belong to game '{gameId}'.");
        }

        var id = SettingId.Create(new DocumentKind(entry.DocumentKind), new SettingPath(entry.Path));

        return new CatalogEntry(id, entry.Label, entry.Category, entry.MachineSpecific, entry.Description);
    }

    private sealed class CatalogFile
    {
        public required string GameId { get; set; }

        public required List<CatalogFileEntry> Entries { get; set; }
    }

    private sealed class CatalogFileEntry
    {
        public required string DocumentKind { get; set; }

        public required List<string> Path { get; set; }

        public required string Label { get; set; }

        public required SettingCategory Category { get; set; }

        public bool MachineSpecific { get; set; }

        public string? Description { get; set; }
    }
}

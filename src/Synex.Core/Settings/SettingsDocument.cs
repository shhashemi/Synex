using System.Collections.Immutable;

namespace Synex.Core.Settings;

/// <summary>
/// The format-neutral, parsed view of one settings file: an ordered,
/// deduplicated list of <see cref="SettingEntry"/> values, all belonging
/// to the same <see cref="Settings.DocumentKind"/>.
/// </summary>
/// <remarks>
/// This is a snapshot, not the source of truth for round-tripping a file
/// — the concrete parser/writer types added in B2 (INI) and B3 (Valve
/// KeyValues) own comments and formatting and produce/consume documents
/// of this shape for everything downstream (classification, diffing,
/// apply-planning) to share one representation.
/// </remarks>
public sealed class SettingsDocument
{
    private readonly ImmutableDictionary<SettingId, SettingEntry> _byId;
    private readonly ImmutableDictionary<SettingPath, SettingEntry> _byPath;

    public DocumentKind Kind { get; }

    public ImmutableArray<SettingEntry> Entries { get; }

    private SettingsDocument(
        DocumentKind kind,
        ImmutableArray<SettingEntry> entries,
        ImmutableDictionary<SettingId, SettingEntry> byId,
        ImmutableDictionary<SettingPath, SettingEntry> byPath)
    {
        Kind = kind;
        Entries = entries;
        _byId = byId;
        _byPath = byPath;
    }

    /// <summary>
    /// Builds a document from a flat list of entries. Throws if any entry
    /// does not belong to <paramref name="kind"/>, or if two entries share
    /// the same path (and therefore the same stable id).
    /// </summary>
    public static SettingsDocument Create(DocumentKind kind, IEnumerable<SettingEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var entryArray = entries.ToImmutableArray();
        var byId = ImmutableDictionary.CreateBuilder<SettingId, SettingEntry>();
        var byPath = ImmutableDictionary.CreateBuilder<SettingPath, SettingEntry>();

        foreach (var entry in entryArray)
        {
            if (entry.DocumentKind != kind)
            {
                throw new ArgumentException(
                    $"Entry '{entry.Id}' belongs to document kind '{entry.DocumentKind}', not '{kind}'.",
                    nameof(entries));
            }

            if (!byPath.TryAdd(entry.Path, entry))
            {
                throw new ArgumentException($"Duplicate setting path '{entry.Path}' in document '{kind}'.", nameof(entries));
            }

            byId.Add(entry.Id, entry);
        }

        return new SettingsDocument(kind, entryArray, byId.ToImmutable(), byPath.ToImmutable());
    }

    public static SettingsDocument Empty(DocumentKind kind) => Create(kind, []);

    public bool TryGetById(SettingId id, out SettingEntry entry) => _byId.TryGetValue(id, out entry!);

    public bool TryGetByPath(SettingPath path, out SettingEntry entry) => _byPath.TryGetValue(path, out entry!);

    public SettingEntry? GetByIdOrDefault(SettingId id) => _byId.GetValueOrDefault(id);

    public SettingEntry? GetByPathOrDefault(SettingPath path) => _byPath.GetValueOrDefault(path);
}

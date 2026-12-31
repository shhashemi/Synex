using Synex.Core.Settings;

using System.Collections.Immutable;

namespace Synex.Core.Profiles;

/// <summary>
/// One saved file belonging to a profile, kept as its exact original raw
/// text — "nothing is lost" (docs/SPEC.md) — rather than only the parsed
/// settings. Re-parsing it with the right B2/B3 parser (chosen by the
/// game definition's declared storage type for this
/// <see cref="DocumentKind"/>) recovers everything needed for
/// classification, diffing and apply-planning.
/// </summary>
public sealed class ProfileDocument(DocumentKind kind, string rawText)
{
    public DocumentKind Kind { get; } = kind;

    public string RawText { get; } = rawText ?? throw new ArgumentNullException(nameof(rawText));
}

/// <summary>
/// A user-named, saved snapshot of a game's settings files: what the
/// selective-apply/share/sync features (B6–B9, E3–E4, F4–F5, G3–G4) all
/// operate on. Immutable — "with"-style methods return a new instance,
/// matching the rest of <c>Synex.Core.Settings</c>.
/// </summary>
public sealed class GameProfile
{
    /// <summary>Stable identifier for this profile, assigned once at creation and never reused.</summary>
    public string Id { get; }

    /// <summary>Matches <see cref="Shared.GameDefinitions.GameDefinition.GameId"/> (e.g. <c>"cs2"</c>).</summary>
    public string GameId { get; }

    /// <summary>The user-chosen name shown in the profile library (step E4).</summary>
    public string Name { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public DateTimeOffset UpdatedAtUtc { get; }

    public ImmutableArray<ProfileDocument> Documents { get; }

    private GameProfile(
        string id,
        string gameId,
        string name,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        ImmutableArray<ProfileDocument> documents)
    {
        Id = id;
        GameId = gameId;
        Name = name;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        Documents = documents;
    }

    /// <summary>Creates a brand-new profile, stamping both timestamps as <paramref name="createdAtUtc"/>.</summary>
    public static GameProfile Create(
        string id,
        string gameId,
        string name,
        DateTimeOffset createdAtUtc,
        IEnumerable<ProfileDocument> documents)
    {
        Validate(id, gameId, name);

        var documentArray = documents.ToImmutableArray();
        EnsureUniqueDocumentKinds(documentArray);

        return new GameProfile(id, gameId, name, createdAtUtc, createdAtUtc, documentArray);
    }

    /// <summary>Reconstructs a profile with explicit, independently tracked timestamps (used when loading from storage).</summary>
    public static GameProfile Restore(
        string id,
        string gameId,
        string name,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        IEnumerable<ProfileDocument> documents)
    {
        Validate(id, gameId, name);

        var documentArray = documents.ToImmutableArray();
        EnsureUniqueDocumentKinds(documentArray);

        return new GameProfile(id, gameId, name, createdAtUtc, updatedAtUtc, documentArray);
    }

    public GameProfile WithName(string newName, DateTimeOffset updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            throw new ArgumentException("Name cannot be null or whitespace.", nameof(newName));
        }

        return new GameProfile(Id, GameId, newName, CreatedAtUtc, updatedAtUtc, Documents);
    }

    public GameProfile WithDocuments(IEnumerable<ProfileDocument> documents, DateTimeOffset updatedAtUtc)
    {
        var documentArray = documents.ToImmutableArray();
        EnsureUniqueDocumentKinds(documentArray);

        return new GameProfile(Id, GameId, Name, CreatedAtUtc, updatedAtUtc, documentArray);
    }

    public ProfileDocument? GetDocumentOrDefault(DocumentKind kind) =>
        Documents.FirstOrDefault(document => document.Kind == kind);

    private static void Validate(string id, string gameId, string name)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Id cannot be null or whitespace.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(gameId))
        {
            throw new ArgumentException("GameId cannot be null or whitespace.", nameof(gameId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name cannot be null or whitespace.", nameof(name));
        }
    }

    private static void EnsureUniqueDocumentKinds(ImmutableArray<ProfileDocument> documents)
    {
        var seen = new HashSet<DocumentKind>();

        foreach (var document in documents)
        {
            if (!seen.Add(document.Kind))
            {
                throw new ArgumentException($"Duplicate document kind '{document.Kind}' in profile.", nameof(documents));
            }
        }
    }
}

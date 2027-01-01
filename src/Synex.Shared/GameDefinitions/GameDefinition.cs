namespace Synex.Shared.GameDefinitions;

/// <summary>
/// The versioned, JSON-serializable description of one supported game:
/// where its settings files live, how its account folders are found,
/// which game processes must be closed before a safe apply, and which
/// files to parse. Adding a game later means adding one of these, not
/// changing code (see docs/SPEC.md).
/// </summary>
/// <remarks>
/// Deliberately a plain data contract with no behavior and no dependency
/// on <c>Synex.Core</c> — it is shared, as-is, between the server (which
/// stores, validates and signs it) and the client (which verifies the
/// signature and loads it). Parsing, validation and the allowed-root
/// safety check live in <c>Synex.Core.GameDefinitions</c> instead.
/// </remarks>
public sealed class GameDefinition
{
    /// <summary>
    /// Monotonically increasing version for this game's definition,
    /// bumped on every published change. Used later (F6) to decide
    /// whether a client needs to download a newer copy.
    /// </summary>
    public required int DefinitionVersion { get; set; }

    /// <summary>
    /// Stable, lowercase game identifier (e.g. <c>"cs2"</c>, <c>"r6"</c>).
    /// Every <see cref="GameFileDefinition.DocumentKind"/> under this game
    /// must start with <c>"{GameId}."</c>.
    /// </summary>
    public required string GameId { get; set; }

    /// <summary>English game name shown in the UI.</summary>
    public required string DisplayName { get; set; }

    /// <summary>The game's own processes, which must be closed before a safe apply. Launchers are not listed.</summary>
    public List<LauncherProcess> LaunchersToClose { get; set; } = [];

    /// <summary>How per-user accounts for this game are discovered on disk.</summary>
    public required AccountSourceDefinition AccountSource { get; set; }

    /// <summary>The settings files this game has, and how to parse each one.</summary>
    public List<GameFileDefinition> Files { get; set; } = [];
}

/// <summary>A process that must not be running during a safe apply.</summary>
public sealed class LauncherProcess
{
    /// <summary>Executable name as it appears in the process list (e.g. <c>"cs2.exe"</c>).</summary>
    public required string ProcessName { get; set; }

    /// <summary>English name for UI messaging (e.g. <c>"Counter-Strike 2"</c>). Falls back to <see cref="ProcessName"/> if omitted.</summary>
    public string? DisplayName { get; set; }
}

/// <summary>
/// The known, hardcoded families of "account root" folders the client
/// knows how to resolve to a real path on disk. A definition can only
/// select one of these — never an arbitrary string — which is what makes
/// the allowed-root safety check meaningful: resolving a root is a fixed
/// piece of client code, not something a definition can redirect.
/// </summary>
public enum KnownRootKind
{
    /// <summary>A Steam <c>userdata/&lt;accountId&gt;</c> folder (used by CS2).</summary>
    SteamUserData,

    /// <summary>A <c>Documents/My Games/Rainbow Six - Siege/&lt;ubisoftId&gt;</c> folder (used by R6).</summary>
    UbisoftR6Documents,
}

/// <summary>Describes how to discover the user's account folders for this game.</summary>
public sealed class AccountSourceDefinition
{
    public required KnownRootKind Kind { get; set; }
}

/// <summary>Which parser/writer (B2 or B3) a <see cref="GameFileDefinition"/> uses.</summary>
public enum SettingsStorageType
{
    Ini,
    KeyValues,
}

/// <summary>One settings file belonging to a game.</summary>
public sealed class GameFileDefinition
{
    /// <summary>
    /// Matches <c>Synex.Core.Settings.DocumentKind.Value</c> once loaded;
    /// must start with <c>"{GameId}."</c> and be unique within the
    /// definition.
    /// </summary>
    public required string DocumentKind { get; set; }

    public required SettingsStorageType StorageType { get; set; }

    /// <summary>Which known root folder family this file lives under (see <see cref="KnownRootKind"/>).</summary>
    public required KnownRootKind AllowedRoot { get; set; }

    /// <summary>
    /// Path relative to the resolved account root, always using
    /// <c>/</c> as the separator regardless of OS. Must not be rooted,
    /// must not contain a drive letter, and must not contain <c>..</c> or
    /// empty segments — enforced by
    /// <c>Synex.Core.GameDefinitions.GameDefinitionLoader</c>.
    /// </summary>
    public required string RelativePath { get; set; }

    /// <summary>
    /// Full setting paths (segments joined by <c>.</c>) holding personal
    /// data. They must never be shared, imported or applied.
    /// </summary>
    public List<string> PrivateSettings { get; set; } = [];
}

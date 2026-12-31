namespace Synex.Core.Settings;

/// <summary>
/// The fixed, game-independent grouping used to present settings to the
/// user (see docs/SPEC.md, "Current settings view"). Per-game catalogs
/// (step B5) map known settings into these groups; anything not in a
/// catalog falls back to <see cref="Other"/> ("Other/Advanced").
/// </summary>
public enum SettingCategory
{
    /// <summary>Key bindings / control mappings.</summary>
    KeyBindings,

    /// <summary>Video and graphics options.</summary>
    Video,

    /// <summary>Audio/sound options.</summary>
    Audio,

    /// <summary>Mouse-specific options (sensitivity, raw input, acceleration, ...).</summary>
    Mouse,

    /// <summary>Crosshair and other gameplay options.</summary>
    CrosshairGameplay,

    /// <summary>
    /// Catch-all for settings with no catalog entry yet ("Other/Advanced"),
    /// and for settings deliberately left uncategorized.
    /// </summary>
    Other,
}

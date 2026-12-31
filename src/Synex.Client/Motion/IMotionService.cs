using System.ComponentModel;

namespace Synex.Client.Motion;

/// <summary>
/// Decides whether the UI may use shadow/blur-like effects and Storyboard
/// animations, per docs/SPEC.md. Two independent choices feed this:
/// the user's own "Light appearance" (ظاهر سبک) toggle, which turns off
/// both effects and animations, and the Windows "Show animations" setting,
/// which this service always respects for animations regardless of Light
/// appearance. Anything that draws a shadow or runs an animation should
/// check this instead of deciding on its own, and re-check when
/// <see cref="PropertyChanged"/> fires: either setting can change while
/// Synex is running.
/// </summary>
public interface IMotionService : INotifyPropertyChanged
{
    /// <summary>Loads the stored Light-appearance choice and starts watching the Windows setting. Call once at startup, before any window is shown.</summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>The user's own choice (step E9's settings screen), independent of the Windows setting.</summary>
    bool LightAppearanceEnabled { get; }

    /// <summary>Whether shadows/blur-like effects may be drawn. False only when Light appearance is on.</summary>
    bool EffectsEnabled { get; }

    /// <summary>Whether Storyboard animations may run. False when Light appearance is on, or when Windows animations are off.</summary>
    bool AnimationsEnabled { get; }

    /// <summary>Updates the choice, persists it via <see cref="Services.IUserSettingsStore"/>, and raises <see cref="PropertyChanged"/>.</summary>
    Task SetLightAppearanceAsync(bool enabled, CancellationToken cancellationToken = default);
}

namespace Synex.Client.Services;

/// <summary>
/// App-level user preferences (not game settings): where to find them is an
/// implementation detail of <see cref="IUserSettingsStore"/>. Extended by
/// step E9 (appearance, path overrides); kept minimal here.
/// </summary>
/// <param name="Culture">BCP-47 UI culture tag. Only "fa-IR" is supported today.</param>
/// <param name="LightAppearanceEnabled">
/// "ظاهر سبک": disables blur/shadows/animations, set by step D3's motion
/// service and the step E9 settings screen.
/// </param>
/// <param name="WelcomeDismissed">The first-run guide was closed by the user.</param>
/// <param name="AccountLookupAllowed">The user agreed that account ids may be sent to other sites to find names.</param>
public sealed record UserSettings(
    string Culture = "fa-IR",
    bool LightAppearanceEnabled = false,
    string? SteamPathOverride = null,
    string? R6DocumentsOverride = null,
    bool WelcomeDismissed = false,
    bool AccountLookupAllowed = false);

/// <summary>Loads and saves <see cref="UserSettings"/> between app runs.</summary>
public interface IUserSettingsStore
{
    /// <summary>
    /// Reads the stored settings, or <see cref="UserSettings"/> defaults if
    /// nothing has been saved yet or the file cannot be read.
    /// </summary>
    Task<UserSettings> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Writes <paramref name="settings"/>, creating the folder if needed.</summary>
    Task SaveAsync(UserSettings settings, CancellationToken cancellationToken = default);
}

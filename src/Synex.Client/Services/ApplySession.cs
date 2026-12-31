using Synex.Core.Profiles;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Selection;

namespace Synex.Client.Services;

/// <summary>
/// The profile being applied and what the user ticked. Filled by the library
/// and the selection screen, read by the preview and apply steps (E6, E7).
/// The target account is <see cref="SelectionContext.Current"/>.
/// </summary>
public sealed class ApplySession
{
    public GameProfile? Profile { get; private set; }

    public IReadOnlyList<ClassifiedSettingEntry> Entries { get; set; } = [];

    public SettingsSelection Selection { get; set; } = SettingsSelection.Empty;

    public void Start(GameProfile profile)
    {
        Profile = profile;
        Entries = [];
        Selection = SettingsSelection.Empty;
    }
}

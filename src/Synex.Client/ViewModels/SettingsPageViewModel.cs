using Synex.Client.Localization;
using Synex.Client.Navigation;

namespace Synex.Client.ViewModels;

/// <summary>Placeholder for the app settings screen (step E9).</summary>
public sealed class SettingsPageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;

    public SettingsPageViewModel(ILocalizationService localization)
    {
        _localization = localization;
    }

    public override string Title => _localization.GetString("Nav.Settings");

    public string Description => _localization.GetString("Page.Settings.Description");
}

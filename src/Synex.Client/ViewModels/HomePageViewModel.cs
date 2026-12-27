using Synex.Client.Localization;
using Synex.Client.Navigation;

namespace Synex.Client.ViewModels;

/// <summary>Start page. Step E1 adds the game and account picker.</summary>
public sealed class HomePageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;

    public HomePageViewModel(ILocalizationService localization)
    {
        _localization = localization;
    }

    public override string Title => _localization.GetString("Nav.Home");

    public string Description => _localization.GetString("Page.Home.Description");
}

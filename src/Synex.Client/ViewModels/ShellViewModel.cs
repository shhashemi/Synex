using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Core.Formatting;

namespace Synex.Client.ViewModels;

/// <summary>
/// One entry in the shell's side navigation list. <paramref name="IconKey"/> is
/// a key into Themes/Icons.xaml (e.g. "Icon.Games"), resolved in XAML by
/// Themes.IconKeyConverter.
/// </summary>
public sealed record NavigationItem(string Title, Type PageType, string IconKey)
{
    public override string ToString() => Title;
}

/// <summary>State behind <see cref="MainWindow"/>: navigation list, current page and today's date.</summary>
public sealed class ShellViewModel : ObservableObject
{
    private readonly IJalaliDateService _dates;
    private NavigationItem? _selectedItem;
    private string _today = string.Empty;

    public ShellViewModel(
        INavigationService navigation,
        ILocalizationService localization,
        IJalaliDateService dates,
        AdSlotViewModel ad,
        UpdateViewModel update)
    {
        Ad = ad;
        Update = update;
        OpenUpdateText = localization.GetString("Update.Open");
        OpenUpdateCommand = new RelayCommand(navigation.NavigateTo<SettingsPageViewModel>);
        Navigation = navigation;
        _dates = dates;
        AppTitle = localization.GetString("AppTitle");
        Items = new[]
        {
            new NavigationItem(localization.GetString("Nav.Home"), typeof(HomePageViewModel), "Icon.Games"),
            new NavigationItem(localization.GetString("Nav.Current"), typeof(CurrentSettingsPageViewModel), "Icon.CurrentSettings"),
            new NavigationItem(localization.GetString("Nav.Profiles"), typeof(ProfileLibraryPageViewModel), "Icon.Profiles"),
            new NavigationItem(localization.GetString("Nav.Backups"), typeof(BackupsPageViewModel), "Icon.Backups"),
            new NavigationItem(localization.GetString("Nav.Account"), typeof(AccountPageViewModel), "Icon.Account"),
            new NavigationItem(localization.GetString("Nav.Settings"), typeof(SettingsPageViewModel), "Icon.Settings"),
        };

        // Pages reached from another page are not in the list: highlight nothing,
        // so that clicking any entry navigates again.
        navigation.PropertyChanged += (_, _) =>
        {
            _selectedItem = Items.FirstOrDefault(i => i.PageType == navigation.CurrentPage?.GetType());
            OnPropertyChanged(nameof(SelectedItem));
        };

        RefreshToday();
        SelectedItem = Items[0];
    }

    public AdSlotViewModel Ad { get; }

    public UpdateViewModel Update { get; }

    public string OpenUpdateText { get; }

    public IRelayCommand OpenUpdateCommand { get; }

    public string AppTitle { get; }

    public IReadOnlyList<NavigationItem> Items { get; }

    public INavigationService Navigation { get; }

    public string Today
    {
        get => _today;
        private set => SetProperty(ref _today, value);
    }

    public NavigationItem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (value is not null && SetProperty(ref _selectedItem, value))
            {
                Navigation.NavigateTo(value.PageType);
            }
        }
    }

    /// <summary>Re-reads the clock, so a window left open past midnight shows the right day.</summary>
    public void RefreshToday() => Today = _dates.FormatLongDate(DateTimeOffset.Now);
}

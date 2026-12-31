using System.ComponentModel;

namespace Synex.Client.Navigation;

/// <summary>
/// View-model-first navigation: the shell shows <see cref="CurrentPage"/> and
/// WPF picks its view through an implicit DataTemplate (Views/PageTemplates.xaml).
/// </summary>
public interface INavigationService : INotifyPropertyChanged
{
    PageViewModel? CurrentPage { get; }

    /// <summary>Resolves <typeparamref name="TPage"/> from DI and makes it current.</summary>
    void NavigateTo<TPage>()
        where TPage : PageViewModel;

    void NavigateTo(Type pageType);
}

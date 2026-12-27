using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace Synex.Client.Navigation;

/// <summary>Only implementation. Page lifetime follows each page's DI registration.</summary>
public sealed class NavigationService : ObservableObject, INavigationService
{
    private readonly IServiceProvider _services;
    private PageViewModel? _currentPage;

    public NavigationService(IServiceProvider services)
    {
        _services = services;
    }

    public PageViewModel? CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public void NavigateTo<TPage>()
        where TPage : PageViewModel => NavigateTo(typeof(TPage));

    public void NavigateTo(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);
        if (!typeof(PageViewModel).IsAssignableFrom(pageType))
        {
            throw new ArgumentException($"{pageType.Name} is not a page view model.", nameof(pageType));
        }

        if (CurrentPage?.GetType() == pageType)
        {
            return;
        }

        var page = (PageViewModel)_services.GetRequiredService(pageType);
        page.OnNavigatedTo();
        CurrentPage = page;
    }
}

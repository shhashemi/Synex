using CommunityToolkit.Mvvm.ComponentModel;

namespace Synex.Client.Navigation;

/// <summary>Base class for every screen shown inside the shell's content area.</summary>
public abstract class PageViewModel : ObservableObject
{
    /// <summary>Localized page title, shown in the shell header and navigation list.</summary>
    public abstract string Title { get; }

    /// <summary>Called each time the page becomes the current one.</summary>
    public virtual void OnNavigatedTo()
    {
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using Synex.Client.Localization;

namespace Synex.Client.ViewModels;

/// <summary>State of the themed yes/no confirm dialog (replaces the native MessageBox).</summary>
public sealed class ConfirmViewModel(ILocalizationService localization, string title, string message)
    : ObservableObject
{
    public string Title => title;

    public string Message => message;

    public string ConfirmText => localization.GetString("Confirm.Yes");

    public string CancelText => localization.GetString("Confirm.No");
}

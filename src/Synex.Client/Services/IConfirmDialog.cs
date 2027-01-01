using System.Windows;
using Synex.Client.Localization;
using Synex.Client.ViewModels;

namespace Synex.Client.Services;

/// <summary>Asks a yes/no question before a destructive action.</summary>
public interface IConfirmDialog
{
    bool Confirm(string title, string message);
}

/// <summary>Shows the themed <see cref="Synex.Client.Views.ConfirmDialog"/> modally, default answer "no".</summary>
public sealed class ConfirmDialog(ILocalizationService localization) : IConfirmDialog
{
    public bool Confirm(string title, string message)
    {
        var dialog = new Synex.Client.Views.ConfirmDialog
        {
            DataContext = new ConfirmViewModel(localization, title, message),
            Owner = Application.Current.MainWindow,
        };

        return dialog.ShowDialog() == true;
    }
}

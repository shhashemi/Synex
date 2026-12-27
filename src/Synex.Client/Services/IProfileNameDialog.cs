using System.Windows;
using Synex.Client.Localization;
using Synex.Client.ViewModels;
using Synex.Client.Views;

namespace Synex.Client.Services;

/// <summary>Asks the user to name a profile before it is saved.</summary>
public interface IProfileNameDialog
{
    /// <summary>Returns the trimmed name, or null if the user cancelled.</summary>
    string? Ask(string suggestedName);
}

/// <summary>Shows <see cref="SaveProfileDialog"/> modally over the main window.</summary>
public sealed class ProfileNameDialog(ILocalizationService localization) : IProfileNameDialog
{
    public string? Ask(string suggestedName)
    {
        var model = new SaveProfileViewModel(localization, suggestedName);
        var dialog = new SaveProfileDialog { DataContext = model, Owner = Application.Current.MainWindow };

        return dialog.ShowDialog() == true ? model.Name.Trim() : null;
    }
}

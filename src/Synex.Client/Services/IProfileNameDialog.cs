using System.Windows;
using Synex.Client.Localization;
using Synex.Client.ViewModels;
using Synex.Client.Views;

namespace Synex.Client.Services;

/// <summary>Asks the user for a profile name.</summary>
public interface IProfileNameDialog
{
    /// <summary>Returns the trimmed name, or null if the user cancelled.</summary>
    string? Ask(string suggestedName);

    /// <summary>Like <see cref="Ask"/>, worded for renaming an existing profile.</summary>
    string? AskNewName(string currentName);

    /// <summary>Asks for an account nickname; empty removes it, null means cancelled.</summary>
    string? AskNickname(string currentNickname);
}

/// <summary>Shows <see cref="SaveProfileDialog"/> modally over the main window.</summary>
public sealed class ProfileNameDialog(ILocalizationService localization) : IProfileNameDialog
{
    public string? Ask(string suggestedName) => Show(new SaveProfileViewModel(localization, suggestedName));

    public string? AskNewName(string currentName) =>
        Show(new SaveProfileViewModel(localization, currentName, isRename: true));

    public string? AskNickname(string currentNickname) =>
        Show(new SaveProfileViewModel(localization, currentNickname, isRename: true, isNickname: true));

    private static string? Show(SaveProfileViewModel model)
    {
        var dialog = new SaveProfileDialog { DataContext = model, Owner = Application.Current.MainWindow };

        return dialog.ShowDialog() == true ? model.Name.Trim() : null;
    }
}

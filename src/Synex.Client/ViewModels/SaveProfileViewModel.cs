using CommunityToolkit.Mvvm.ComponentModel;
using Synex.Client.Localization;

namespace Synex.Client.ViewModels;

/// <summary>State of the name dialog: saving or renaming a profile, or naming an account.</summary>
public sealed class SaveProfileViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly bool _isRename;
    private readonly bool _isNickname;
    private string _name;

    public SaveProfileViewModel(
        ILocalizationService localization, string suggestedName, bool isRename = false, bool isNickname = false)
    {
        _isNickname = isNickname;
        _isRename = isRename;
        _localization = localization;
        _name = suggestedName;
    }

    /// <summary>Naming an account rather than a profile.</summary>
    public bool IsNickname => _isNickname;

    public string Title => _localization.GetString(
        _isNickname ? "Picker.Nickname" : _isRename ? "Library.Rename" : "Save.Title");

    public string NameLabel => _localization.GetString(_isNickname ? "Picker.NicknameLabel" : "Save.Name");

    public string PrivacyNote => _isRename ? string.Empty : _localization.GetString("Save.PrivacyNote");

    public string SaveText => _localization.GetString("Save.Confirm");

    public string CancelText => _localization.GetString("Save.Cancel");

    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value))
            {
                OnPropertyChanged(nameof(CanSave));
            }
        }
    }

    // An empty nickname is how it gets removed.
    public bool CanSave => _isNickname || !string.IsNullOrWhiteSpace(Name);
}

using CommunityToolkit.Mvvm.ComponentModel;
using Synex.Client.Localization;

namespace Synex.Client.ViewModels;

/// <summary>State of the profile-name dialog, used for saving and renaming.</summary>
public sealed class SaveProfileViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly bool _isRename;
    private string _name;

    public SaveProfileViewModel(ILocalizationService localization, string suggestedName, bool isRename = false)
    {
        _isRename = isRename;
        _localization = localization;
        _name = suggestedName;
    }

    public string Title => _localization.GetString(_isRename ? "Library.Rename" : "Save.Title");

    public string NameLabel => _localization.GetString("Save.Name");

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

    public bool CanSave => !string.IsNullOrWhiteSpace(Name);
}

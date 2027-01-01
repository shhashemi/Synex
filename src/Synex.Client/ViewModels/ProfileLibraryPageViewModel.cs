using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Formatting;
using Synex.Core.Profiles;
using Synex.Shared;

namespace Synex.Client.ViewModels;

/// <summary>One row of the profile library.</summary>
public sealed record ProfileRow(GameProfile Profile, string Name, string Details)
{
    public override string ToString() => $"{Name} {Details}";
}

/// <summary>Lists the saved profiles to apply, rename or delete.</summary>
public sealed class ProfileLibraryPageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly ProfileRepository _profiles;
    private readonly BuiltInDefinitions _definitions;
    private readonly IJalaliDateService _dates;
    private readonly IProfileNameDialog _nameDialog;
    private readonly IConfirmDialog _confirmDialog;
    private readonly ILogger<ProfileLibraryPageViewModel> _logger;
    private IReadOnlyList<ProfileRow> _rows = [];
    private ProfileRow? _selected;
    private string _message = string.Empty;

    public ProfileLibraryPageViewModel(
        ILocalizationService localization,
        ProfileRepository profiles,
        BuiltInDefinitions definitions,
        IJalaliDateService dates,
        IProfileNameDialog nameDialog,
        IConfirmDialog confirmDialog,
        ILogger<ProfileLibraryPageViewModel> logger,
        ApplySession session,
        INavigationService navigation,
        ShareViewModel share)
    {
        Share = share;
        share.LibraryChanged += (_, _) => Reload();
        ApplyCommand = new RelayCommand(
            () =>
            {
                if (Selected is { } row)
                {
                    session.Start(row.Profile);
                    navigation.NavigateTo<ApplyPageViewModel>();
                }
            },
            () => Selected is not null);
        _localization = localization;
        _profiles = profiles;
        _definitions = definitions;
        _dates = dates;
        _nameDialog = nameDialog;
        _confirmDialog = confirmDialog;
        _logger = logger;
        RenameCommand = new RelayCommand(Rename, () => Selected is not null);
        DeleteCommand = new RelayCommand(Delete, () => Selected is not null);
    }

    public override string Title => _localization.GetString("Nav.Profiles");

    public string RenameText => _localization.GetString("Library.Rename");

    public string DeleteText => _localization.GetString("Library.Delete");

    public string ApplyText => _localization.GetString("Library.Apply");

    public ShareViewModel Share { get; }

    public IRelayCommand ApplyCommand { get; }

    public IRelayCommand RenameCommand { get; }

    public IRelayCommand DeleteCommand { get; }

    public IReadOnlyList<ProfileRow> Rows
    {
        get => _rows;
        private set => SetProperty(ref _rows, value);
    }

    public ProfileRow? Selected
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value))
            {
                ApplyCommand.NotifyCanExecuteChanged();
                RenameCommand.NotifyCanExecuteChanged();
                DeleteCommand.NotifyCanExecuteChanged();
                Share.Select(value?.Profile);
            }
        }
    }

    /// <summary>Empty-library or error text.</summary>
    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public override void OnNavigatedTo() => Reload();

    // Profiles are a handful of small local files, so they are read directly.
    private void Reload()
    {
        var previous = Selected?.Profile.Id;

        try
        {
            Rows = _profiles.List().Select(ToRow).ToList();
            Message = Rows.Count == 0 ? _localization.GetString("Library.Empty") : string.Empty;
        }
        catch (Exception ex)
        {
            Fail("Listing", ex);
            Rows = [];
        }

        Selected = Rows.FirstOrDefault(r => r.Profile.Id == previous);
    }

    private ProfileRow ToRow(GameProfile profile)
    {
        var game = _definitions.All.FirstOrDefault(d => d.GameId == profile.GameId)?.DisplayName ?? profile.GameId;
        return new ProfileRow(profile, profile.Name, $"{GameName.InText(game)} · {_dates.FormatDateTime(profile.UpdatedAtUtc)}");
    }

    private void Rename()
    {
        if (Selected is not { } row)
        {
            return;
        }

        var name = _nameDialog.AskNewName(row.Name);
        if (name is null || name == row.Name)
        {
            return;
        }

        try
        {
            _profiles.Save(row.Profile.WithName(name, DateTimeOffset.UtcNow));
            Reload();
        }
        catch (Exception ex)
        {
            Fail("Renaming", ex);
        }
    }

    private void Delete()
    {
        if (Selected is not { } row)
        {
            return;
        }

        var question = string.Format(_localization.GetString("Library.ConfirmDelete"), row.Name);
        if (!_confirmDialog.Confirm(DeleteText, question))
        {
            return;
        }

        try
        {
            _profiles.Delete(row.Profile.Id);
            Reload();
        }
        catch (Exception ex)
        {
            Fail("Deleting", ex);
        }
    }

    private void Fail(string action, Exception ex)
    {
        // Only the type: messages contain the user's profile folder path.
        _logger.LogError("{Action} profiles failed: {Error}.", action, ex.GetType().Name);
        Message = _localization.GetString("Library.Failed");
    }
}

using System.Runtime.InteropServices;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Services;
using Synex.Core.Formatting;
using Synex.Core.Online;
using Synex.Core.Profiles;
using Synex.Shared.Profiles;

namespace Synex.Client.ViewModels;

/// <summary>One active share code of the selected profile.</summary>
public sealed record ShareCodeRow(Guid Id, string Code, string Details)
{
    public override string ToString() => $"{Code} {Details}";
}

/// <summary>Share codes in the profile library: create, copy and revoke for the selected profile, and import.</summary>
public sealed class ShareViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly ProfileShareService _shares;
    private readonly SynexApiClient _api;
    private readonly BuiltInDefinitions _definitions;
    private readonly IJalaliDateService _dates;
    private readonly IConfirmDialog _confirmDialog;
    private readonly ILogger<ShareViewModel> _logger;
    private GameProfile? _profile;
    private IReadOnlyList<ShareCodeRow> _codes = [];
    private ShareCodeRow? _selectedCode;
    private string _importCode = string.Empty;
    private string _message = string.Empty;
    private bool _isBusy;
    private int _listVersion;

    public ShareViewModel(
        ILocalizationService localization,
        ProfileShareService shares,
        SynexApiClient api,
        BuiltInDefinitions definitions,
        IJalaliDateService dates,
        IConfirmDialog confirmDialog,
        ILogger<ShareViewModel> logger)
    {
        _localization = localization;
        _shares = shares;
        _api = api;
        _definitions = definitions;
        _dates = dates;
        _confirmDialog = confirmDialog;
        _logger = logger;
        CreateCommand = new AsyncRelayCommand(() => RunAsync(CreateAsync), () => HasProfile);
        ImportCommand = new AsyncRelayCommand(() => RunAsync(ImportAsync));
        RevokeCommand = new AsyncRelayCommand(() => RunAsync(RevokeAsync), () => SelectedCode is not null);
        CopyCommand = new RelayCommand(Copy, () => SelectedCode is not null);
    }

    /// <summary>Raised when the local profiles may have changed.</summary>
    public event EventHandler? LibraryChanged;

    public string TitleText => _localization.GetString("Share.Title");

    public string CreateText => _localization.GetString("Share.Create");

    public string CopyText => _localization.GetString("Share.Copy");

    public string RevokeText => _localization.GetString("Share.Revoke");

    public string ImportLabel => _localization.GetString("Share.ImportLabel");

    public string ImportText => _localization.GetString("Share.Import");

    public IAsyncRelayCommand CreateCommand { get; }

    public IAsyncRelayCommand ImportCommand { get; }

    public IAsyncRelayCommand RevokeCommand { get; }

    public IRelayCommand CopyCommand { get; }

    public bool HasProfile => _profile is not null;

    /// <summary>The library is disabled while a request runs, so local files do not change under it.</summary>
    public bool IsIdle => !_isBusy;

    public IReadOnlyList<ShareCodeRow> Codes
    {
        get => _codes;
        private set => SetProperty(ref _codes, value);
    }

    public ShareCodeRow? SelectedCode
    {
        get => _selectedCode;
        set
        {
            if (SetProperty(ref _selectedCode, value))
            {
                RevokeCommand.NotifyCanExecuteChanged();
                CopyCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string ImportCode
    {
        get => _importCode;
        set => SetProperty(ref _importCode, value);
    }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    /// <summary>Follows the library's selection and loads that profile's codes.</summary>
    public void Select(GameProfile? profile)
    {
        _profile = profile;
        Codes = [];
        SelectedCode = null;
        OnPropertyChanged(nameof(HasProfile));
        CreateCommand.NotifyCanExecuteChanged();

        // A running action reloads the codes itself and owns the message.
        if (!_isBusy)
        {
            Message = string.Empty;
            _ = LoadCodesAsync();
        }
    }

    private async Task LoadCodesAsync()
    {
        var version = ++_listVersion;
        if (_profile is not { } profile)
        {
            return;
        }

        try
        {
            if (!await _api.IsSignedInAsync())
            {
                return;
            }

            var result = await _shares.ListAsync(profile.Id);

            // The selection may have moved on while the server answered.
            if (version != _listVersion)
            {
                return;
            }

            if (result.Value is { } codes)
            {
                Codes = codes.Select(ToRow).ToList();
            }
            else
            {
                Message = Describe(result.Error);
            }
        }
        catch (Exception ex)
        {
            Fail("Listing", ex);
        }
    }

    private async Task RunAsync(Func<Task<string>> action)
    {
        if (_isBusy)
        {
            return;
        }

        SetBusy(true);
        Message = string.Empty;
        var message = string.Empty;
        try
        {
            message = await _api.IsSignedInAsync() ? await action() : Text("Share.SignedOut");
        }
        catch (Exception ex)
        {
            Fail("Changing", ex);
            message = Message;
        }
        finally
        {
            SetBusy(false);
        }

        Message = message;
        await LoadCodesAsync();
    }

    private async Task<string> CreateAsync()
    {
        if (_profile is not { } profile)
        {
            return string.Empty;
        }

        var definition = _definitions.All.FirstOrDefault(d => d.GameId == profile.GameId);
        if (definition is null)
        {
            return Text("Share.Failed");
        }

        var result = await _shares.CreateAsync(definition, profile);

        // Privacy cleanup or sync may have rewritten the local file.
        LibraryChanged?.Invoke(this, EventArgs.Empty);

        return result.Value is { } share
            ? string.Format(Text("Share.Created"), share.Code)
            : Describe(result.Error);
    }

    private async Task<string> ImportAsync()
    {
        if (SignInInput.NormalizeCode(ImportCode) is not { } code)
        {
            return Text("Share.BadCode");
        }

        var result = await _shares.ImportAsync(code, _definitions.All);
        if (result.Value is not { } profile)
        {
            return result.Error == ApiError.NotFound ? Text("Share.BadCode") : Describe(result.Error);
        }

        ImportCode = string.Empty;
        LibraryChanged?.Invoke(this, EventArgs.Empty);
        return string.Format(Text("Share.Imported"), profile.Name);
    }

    private async Task<string> RevokeAsync()
    {
        if (SelectedCode is not { } row
            || !_confirmDialog.Confirm(RevokeText, string.Format(Text("Share.ConfirmRevoke"), row.Code)))
        {
            return string.Empty;
        }

        var result = await _shares.RevokeAsync(row.Id);
        return result.IsSuccess ? Text("Share.Revoked") : Describe(result.Error);
    }

    private void Copy()
    {
        if (SelectedCode is not { } row)
        {
            return;
        }

        try
        {
            Clipboard.SetText(row.Code);
            Message = Text("Share.Copied");
        }
        catch (ExternalException)
        {
            // Another program is holding the clipboard.
            Message = Text("Share.CopyFailed");
        }
    }

    private ShareCodeRow ToRow(ShareCodeSummary share)
    {
        var expiry = share.ExpiresAtUtc is { } expires ? _dates.FormatDateTime(expires) : "-";
        return new ShareCodeRow(share.Id, share.Code, string.Format(Text("Share.Details"), expiry, share.RedeemCount));
    }

    private string Describe(ApiError error) => Text(error switch
    {
        ApiError.Unauthorized => "Share.SignedOut",
        ApiError.InvalidRequest => "Share.Limit",
        ApiError.Offline => "Account.Offline",
        ApiError.TooManyRequests => "Account.TooMany",
        ApiError.UpdateRequired => "Update.Required",
        _ => "Share.Failed",
    });

    private string Text(string key) => _localization.GetString(key);

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        OnPropertyChanged(nameof(IsIdle));
    }

    private void Fail(string action, Exception ex)
    {
        // Only the type: messages may contain the user's profile folder path.
        _logger.LogError("{Action} share codes failed: {Error}.", action, ex.GetType().Name);
        Message = Text("Share.Failed");
    }
}

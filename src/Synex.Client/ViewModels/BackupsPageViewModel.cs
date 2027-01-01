using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Accounts;
using Synex.Core.Formatting;
using Synex.Core.Settings.Apply;
using Synex.Shared;
using Synex.Core.Updates;

namespace Synex.Client.ViewModels;

/// <summary>One row of the backup list.</summary>
public sealed record BackupRow(BackupInfo Backup, AccountIdentity Account, string Name, string Details)
{
    public override string ToString() => $"{Name} {Details} {Account.Subtitle}";
}

/// <summary>Lists the backups made before each change and restores one.</summary>
public sealed class BackupsPageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly BackupLibrary _library;
    private readonly ActivityTracker _activity;
    private readonly BuiltInDefinitions _definitions;
    private readonly IJalaliDateService _dates;
    private readonly IConfirmDialog _confirm;
    private readonly ILogger<BackupsPageViewModel> _logger;
    private readonly SteamAccountNames _steamNames;
    private readonly AccountNicknames _nicknames;
    private IReadOnlyList<BackupRow> _rows = [];
    private BackupRow? _selected;
    private string _message = string.Empty;
    private bool _busy;

    public BackupsPageViewModel(
        ILocalizationService localization,
        BackupLibrary library,
        BuiltInDefinitions definitions,
        IJalaliDateService dates,
        IConfirmDialog confirm,
        ILogger<BackupsPageViewModel> logger,
        SteamAccountNames steamNames,
        AccountNicknames nicknames,
        ActivityTracker activity)
    {
        _activity = activity;
        _localization = localization;
        _library = library;
        _definitions = definitions;
        _dates = dates;
        _confirm = confirm;
        _logger = logger;
        _steamNames = steamNames;
        _nicknames = nicknames;
        RestoreCommand = new AsyncRelayCommand(RestoreAsync, () => Selected is not null && !_busy);
    }

    public override string Title => _localization.GetString("Nav.Backups");

    public string RestoreText => _localization.GetString("Backups.Restore");

    public IAsyncRelayCommand RestoreCommand { get; }

    public IReadOnlyList<BackupRow> Rows
    {
        get => _rows;
        private set => SetProperty(ref _rows, value);
    }

    public BackupRow? Selected
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value))
            {
                RestoreCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public override void OnNavigatedTo()
    {
        Message = string.Empty;
        Reload();
    }

    private void Reload()
    {
        try
        {
            var names = _steamNames.Read();
            Rows = _library.List(_definitions.All).Select(backup => ToRow(backup, names)).ToList();
            if (Rows.Count == 0)
            {
                Message = _localization.GetString("Backups.Empty");
            }
        }
        catch (Exception ex)
        {
            Rows = [];
            Fail("Listing", ex);
        }

        Selected = null;
    }

    private BackupRow ToRow(BackupInfo backup, IReadOnlyDictionary<string, string> names)
    {
        var account = _nicknames.Identify(backup.Definition.AccountSource.Kind, backup.AccountId, names);

        return new BackupRow(
            backup,
            account,
            $"{GameName.InText(backup.Definition.DisplayName)} · {_dates.FormatDateTime(backup.CreatedAtUtc)}",
            // U+200E keeps the Latin account id in order inside the RTL text.
            string.Format(
                _localization.GetString("Backups.Details"),
                "\u200E" + account.Title,
                backup.Manifest.Entries.Length));
    }

    private async Task RestoreAsync()
    {
        // An update must not restart the app before the restore ends.
        using var work = _activity.Begin();

        if (Selected is not { } row
            || !_confirm.Confirm(RestoreText, string.Format(_localization.GetString("Backups.Confirm"), row.Name)))
        {
            return;
        }

        _busy = true;
        RestoreCommand.NotifyCanExecuteChanged();
        Message = _localization.GetString("Loading");

        try
        {
            var report = await Task.Run(() => _library.Restore(row.Backup));

            if (report.Kind == RestoreOutcomeKind.Blocked)
            {
                Message = string.Format(
                    _localization.GetString("Run.Blocked"),
                    string.Join("، ", report.Running.Select(p => GameName.InText(p.DisplayName ?? p.ProcessName)).Distinct()));
                return;
            }

            Reload();
            Message = _localization.GetString(
                report.Kind == RestoreOutcomeKind.Restored ? "Backups.Done" : "Backups.Failed");
        }
        catch (Exception ex)
        {
            Fail("Restoring", ex);
        }
        finally
        {
            _busy = false;
            RestoreCommand.NotifyCanExecuteChanged();
        }
    }

    private void Fail(string action, Exception ex)
    {
        // Only the type: messages contain paths with account ids.
        _logger.LogError("{Action} backups failed: {Error}.", action, ex.GetType().Name);
        Message = _localization.GetString("Backups.Failed");
    }
}

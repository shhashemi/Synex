using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Services;
using Synex.Core.Accounts;
using Synex.Core.Detection;
using Synex.Core.Settings.Apply;
using Synex.Shared.GameDefinitions;
using Synex.Shared;
using Synex.Core.Updates;

namespace Synex.Client.ViewModels;

/// <summary>Another account that can receive the same settings. Personal data: never log it.</summary>
public sealed class TargetAccountItem(GameAccount account, AccountIdentity identity) : ObservableObject
{
    private bool _isChosen;

    public GameAccount Account { get; } = account;

    public string Title => Identity.Title;

    public string? Subtitle => Identity.Subtitle;

    private AccountIdentity Identity { get; } = identity;

    public bool IsChosen
    {
        get => _isChosen;
        set => SetProperty(ref _isChosen, value);
    }

    // Screen readers announce list rows through ToString.
    public override string ToString() => $"{Title} {Subtitle}".TrimEnd();
}

/// <summary>The apply button of the preview screen, with its progress and result.</summary>
public sealed class ApplyRunViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly ApplySession _session;
    private readonly ApplyFlow _flow;
    private readonly ActivityTracker _activity;
    private readonly IConfirmDialog _confirm;
    private readonly ILogger<ApplyRunViewModel> _logger;
    private readonly GameScanner _scanner;
    private readonly SteamAccountNames _steamNames;
    private readonly AccountNicknames _nicknames;
    private GameSelection? _target;
    private int _changes;
    private bool _isBusy;
    private string _status = string.Empty;

    public ApplyRunViewModel(
        ILocalizationService localization,
        ApplySession session,
        ApplyFlow flow,
        IConfirmDialog confirm,
        ILogger<ApplyRunViewModel> logger,
        GameScanner scanner,
        SteamAccountNames steamNames,
        AccountNicknames nicknames,
        ActivityTracker activity)
    {
        _activity = activity;
        _scanner = scanner;
        _steamNames = steamNames;
        _nicknames = nicknames;
        _localization = localization;
        _session = session;
        _flow = flow;
        _confirm = confirm;
        _logger = logger;
        ApplyCommand = new AsyncRelayCommand(ApplyAsync, () => _target is not null && (_changes > 0 || Others.Any(o => o.IsChosen)));
    }

    /// <summary>Raised after files may have changed, so the preview can be rebuilt.</summary>
    public event EventHandler? Applied;

    public string ApplyText => _localization.GetString("Run.Apply");

    public string CloudWarning => _localization.GetString("Run.CloudWarning");

    public IAsyncRelayCommand ApplyCommand { get; }

    public string OthersHeader => _localization.GetString("Run.Others");

    /// <summary>The game's other accounts; the previewed one is always a target.</summary>
    public ObservableCollection<TargetAccountItem> Others { get; } = [];

    public bool ShowOthers => _target is not null && Others.Count > 0;

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>Progress stage or result of the last run.</summary>
    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    /// <summary>Sets what the preview currently shows; a null target disables applying.</summary>
    public void Offer(GameSelection? target, int changes)
    {
        _target = target;
        _changes = changes;
        OnPropertyChanged(nameof(ShowOthers));
        ApplyCommand.NotifyCanExecuteChanged();

        if (target is not null)
        {
            _ = LoadOthersAsync(target);
        }
    }

    /// <summary>Forgets the previous result, unless a run is still going.</summary>
    public void Reset()
    {
        if (!IsBusy)
        {
            Status = string.Empty;
            Others.Clear();
        }
    }

    private async Task LoadOthersAsync(GameSelection target)
    {
        try
        {
            // Registry and disk access stay off the UI thread.
            var (scan, names) = await Task.Run(
                () => (_scanner.Scan(target.Definition), _steamNames.Read()));

            // A newer preview replaced this one while scanning.
            if (!ReferenceEquals(_target, target))
            {
                return;
            }

            var chosen = Others.Where(o => o.IsChosen)
                .Select(o => o.Account.RootPath)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            Others.Clear();

            foreach (var account in scan.Accounts.Select(a => a.Account))
            {
                if (string.Equals(account.RootPath, target.Account.RootPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var item = new TargetAccountItem(account, Identify(account, names))
                {
                    IsChosen = chosen.Contains(account.RootPath),
                };
                item.PropertyChanged += (_, _) => ApplyCommand.NotifyCanExecuteChanged();
                Others.Add(item);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Listing other accounts failed: {Error}.", ex.GetType().Name);
            Others.Clear();
        }

        OnPropertyChanged(nameof(ShowOthers));
        ApplyCommand.NotifyCanExecuteChanged();
    }

    private AccountIdentity Identify(GameAccount account, IReadOnlyDictionary<string, string> names) =>
        _nicknames.Identify(account.Kind, account.AccountId, names);

    // U+200E keeps Latin names and ids in order inside the RTL text.
    private string Label(GameAccount account, IReadOnlyDictionary<string, string> names)
    {
        var identity = Identify(account, names);
        return identity.Subtitle is null
            ? $"\u200E{identity.Title}"
            : $"\u200E{identity.Title} ({identity.Subtitle})";
    }

    private async Task ApplyAsync()
    {
        if (_target is not { } target)
        {
            return;
        }

        // An update must not restart the app before this run ends.
        using var work = _activity.Begin();

        // Fixed now: the user can navigate while the run is in progress.
        var entries = _session.Entries;
        var selection = _session.Selection;

        // The previewed account first, then the ticked ones.
        var accounts = Others.Where(o => o.IsChosen).Select(o => o.Account).Prepend(target.Account).ToList();

        try
        {
            var running = _flow.FindRunning(target.Definition);
            if (running.Count > 0)
            {
                Status = Blocked(running);
                return;
            }

            var names = await Task.Run(() => _steamNames.Read());
            var question = string.Format(
                    _localization.GetString("Run.Confirm"),
                    string.Join("\n", accounts.Select(a => Label(a, names))))
                + "\n" + CloudWarning;
            if (!_confirm.Confirm(ApplyText, question))
            {
                return;
            }

            IsBusy = true;
            Status = _localization.GetString("Run.Stage.Writing");
            var backups = Path.Combine(AppPaths.Backups, target.Definition.GameId);

            var results = await Task.Run(() =>
                _flow.RunMany(target.Definition, accounts, entries, selection, backups));

            Status = string.Join("\n\n", results.Select(r => $"{Label(r.Account, names)}\n{Describe(r)}"));

            IsBusy = false;
            if (results.Any(r => r.Report is null || r.Report.Execution is not null))
            {
                Applied?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            // Only the type: messages contain paths with account ids.
            _logger.LogError("Apply failed: {Error}.", ex.GetType().Name);
            Status = _localization.GetString("Run.Error");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string Describe(AccountApplyResult result)
    {
        if (result.Report is null)
        {
            _logger.LogError("Apply failed: {Error}.", result.ErrorType);
            return _localization.GetString("Run.Error");
        }

        var text = Describe(result.Report);

        // Some files were written, others do not exist on this account.
        return result.Report.Kind != ApplyOutcomeKind.TargetNotReady && result.Report.MissingFiles is { Count: > 0 }
            ? text + "\n" + _localization.GetString("Run.SomeMissing")
            : text;
    }

    private string Describe(ApplyReport report)
    {
        switch (report.Kind)
        {
            case ApplyOutcomeKind.Blocked:
                return Blocked(report.Running);

            case ApplyOutcomeKind.NoChanges:
                return _localization.GetString("Run.NoChanges");

            case ApplyOutcomeKind.TargetNotReady:
                return _localization.GetString("Run.TargetNotReady");

            default:
                var execution = report.Execution!;
                var failed = execution.Outcomes.Where(o => o.Status == FileApplyStatus.Failed).ToList();
                foreach (var outcome in failed)
                {
                    _logger.LogError("Apply failed for {Document}.", outcome.Kind);
                }

                _logger.LogInformation("Apply finished; backup {BackupId}.", execution.Manifest.BackupId);

                // U+200E keeps the path in order inside the RTL text.
                return string.Format(
                    _localization.GetString(failed.Count == 0 ? "Run.Done" : "Run.Partial"),
                    "\u200E" + execution.Manifest.BackupDirectory);
        }
    }

    private string Blocked(IReadOnlyList<LauncherProcess> running) => string.Format(
        _localization.GetString("Run.Blocked"),
        string.Join("، ", running.Select(p => GameName.InText(p.DisplayName ?? p.ProcessName)).Distinct()));
}

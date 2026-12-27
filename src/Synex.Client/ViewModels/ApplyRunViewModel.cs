using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Services;
using Synex.Core.Settings.Apply;
using Synex.Shared.GameDefinitions;

namespace Synex.Client.ViewModels;

/// <summary>The apply button of the preview screen, with its progress and result.</summary>
public sealed class ApplyRunViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly ApplySession _session;
    private readonly ApplyFlow _flow;
    private readonly IConfirmDialog _confirm;
    private readonly ILogger<ApplyRunViewModel> _logger;
    private GameSelection? _target;
    private int _changes;
    private bool _isBusy;
    private string _status = string.Empty;

    public ApplyRunViewModel(
        ILocalizationService localization,
        ApplySession session,
        ApplyFlow flow,
        IConfirmDialog confirm,
        ILogger<ApplyRunViewModel> logger)
    {
        _localization = localization;
        _session = session;
        _flow = flow;
        _confirm = confirm;
        _logger = logger;
        ApplyCommand = new AsyncRelayCommand(ApplyAsync, () => _target is not null && _changes > 0);
    }

    /// <summary>Raised after files may have changed, so the preview can be rebuilt.</summary>
    public event EventHandler? Applied;

    public string ApplyText => _localization.GetString("Run.Apply");

    public string CloudWarning => _localization.GetString("Run.CloudWarning");

    public IAsyncRelayCommand ApplyCommand { get; }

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
        ApplyCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Forgets the previous result, unless a run is still going.</summary>
    public void Reset()
    {
        if (!IsBusy)
        {
            Status = string.Empty;
        }
    }

    private async Task ApplyAsync()
    {
        if (_target is not { } target)
        {
            return;
        }

        // Fixed now: the user can navigate while the run is in progress.
        var entries = _session.Entries;
        var selection = _session.Selection;

        try
        {
            var running = _flow.FindRunning(target.Definition);
            if (running.Count > 0)
            {
                Status = Blocked(running);
                return;
            }

            var question = string.Format(_localization.GetString("Run.Confirm"), _changes) + " " + CloudWarning;
            if (!_confirm.Confirm(ApplyText, question))
            {
                return;
            }

            IsBusy = true;
            var backups = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Synex",
                "backups",
                target.Definition.GameId);

            // Progress<T> posts back to the UI thread.
            var progress = new Progress<ApplyStage>(stage =>
            {
                if (IsBusy)
                {
                    Status = _localization.GetString($"Run.Stage.{stage}");
                }
            });

            var report = await Task.Run(() =>
                _flow.Run(target.Definition, target.Account, entries, selection, backups, progress));

            IsBusy = false;
            Status = Describe(report);

            if (report.Execution is not null)
            {
                Applied?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            // Only the type: messages contain paths with account ids.
            _logger.LogError("Apply failed: {Error}.", ex.GetType().Name);
            IsBusy = false;
            Status = _localization.GetString("Run.Error");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string Describe(ApplyReport report)
    {
        switch (report.Kind)
        {
            case ApplyOutcomeKind.Blocked:
                return Blocked(report.Running);

            case ApplyOutcomeKind.NoChanges:
                return _localization.GetString("Run.NoChanges");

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
        string.Join("، ", running.Select(p => p.DisplayName ?? p.ProcessName)));
}

using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Core.Online;
using Synex.Shared.Updates;
using Velopack;

namespace Synex.Client.ViewModels;

/// <summary>
/// Checks, downloads and installs updates with Velopack, and tells the shell
/// when to show the update banner. Restarting is always the user's own click.
/// </summary>
public sealed class UpdateViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly MinimumVersionHandler _gate;
    private readonly ILogger<UpdateViewModel> _logger;
    private readonly Lazy<UpdateManager> _manager;
    private UpdateInfo? _available;
    private bool _downloaded;
    private string _message = string.Empty;

    public UpdateViewModel(
        ILocalizationService localization,
        MinimumVersionHandler gate,
        Uri serverAddress,
        ILogger<UpdateViewModel> logger)
    {
        _localization = localization;
        _gate = gate;
        _logger = logger;
        _manager = new(() => new UpdateManager(new Uri(serverAddress, UpdateRoutes.Feed.TrimStart('/')).AbsoluteUri));
        CheckCommand = new AsyncRelayCommand(CheckAsync);
        DownloadCommand = new AsyncRelayCommand(DownloadAsync, () => _available is not null && !_downloaded);
        RestartCommand = new RelayCommand(Restart, () => _downloaded);

        gate.Changed += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            OnPropertyChanged(nameof(ShowBanner));
            OnPropertyChanged(nameof(BannerText));
            if (gate.UpdateRequired)
            {
                _ = CheckCommand.ExecuteAsync(null);
            }
        });
    }

    public static Version CurrentVersion => typeof(UpdateViewModel).Assembly.GetName().Version ?? new Version(0, 0, 0);

    public string HeaderText => Text("Update.Header");

    public string VersionText => string.Format(Text("Update.Version"), CurrentVersion.ToString(3));

    public string CheckText => Text("Update.Check");

    public string DownloadText => Text("Update.Download");

    public string RestartText => Text("Update.Restart");

    public IAsyncRelayCommand CheckCommand { get; }

    public IAsyncRelayCommand DownloadCommand { get; }

    public IRelayCommand RestartCommand { get; }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public bool ShowBanner => _gate.UpdateRequired || _available is not null;

    public string BannerText => Text(_gate.UpdateRequired ? "Update.Required" : "Update.Banner");

    private async Task CheckAsync()
    {
        try
        {
            var manager = _manager.Value;

            // A build run from source or a plain folder cannot update itself.
            if (!manager.IsInstalled)
            {
                Message = Text("Update.NotInstalled");
                return;
            }

            if (_downloaded)
            {
                return;
            }

            Message = Text("Update.Checking");
            _available = await manager.CheckForUpdatesAsync();
            Message = _available is null
                ? Text("Update.UpToDate")
                : string.Format(Text("Update.Available"), _available.TargetFullRelease.Version);
        }
        catch (Exception ex)
        {
            Fail("Checking", ex);
        }

        Refresh();
    }

    private async Task DownloadAsync()
    {
        if (_available is not { } update)
        {
            return;
        }

        try
        {
            Message = Text("Update.Downloading");
            await _manager.Value.DownloadUpdatesAsync(update);
            _downloaded = true;
            Message = Text("Update.Ready");
        }
        catch (Exception ex)
        {
            Fail("Downloading", ex);
        }

        Refresh();
    }

    private void Restart()
    {
        if (_available is not { } update)
        {
            return;
        }

        try
        {
            _manager.Value.ApplyUpdatesAndRestart(update.TargetFullRelease);
        }
        catch (Exception ex)
        {
            Fail("Installing", ex);
        }
    }

    private void Refresh()
    {
        DownloadCommand.NotifyCanExecuteChanged();
        RestartCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ShowBanner));
    }

    private string Text(string key) => _localization.GetString(key);

    private void Fail(string action, Exception ex)
    {
        // Only the type: messages may contain local paths.
        _logger.LogWarning("{Action} an update failed: {Error}.", action, ex.GetType().Name);
        Message = Text("Update.Failed");
    }
}

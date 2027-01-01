using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Synex.Client.Localization;
using Synex.Client.Services;
using Synex.Core.Formatting;
using Synex.Core.Online;
using Synex.Core.Updates;

namespace Synex.Client.ViewModels;

/// <summary>
/// Runs the automatic updates (at startup, on a timer and when the server
/// requires one) and shows their status. Nothing here asks the user anything.
/// </summary>
public sealed class UpdateViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly IJalaliDateService _dates;
    private readonly MinimumVersionHandler _gate;
    private readonly AutoUpdater _updater;
    private readonly VelopackUpdateClient _client;
    private readonly DispatcherTimer _timer = new();

    public UpdateViewModel(
        ILocalizationService localization,
        IJalaliDateService dates,
        MinimumVersionHandler gate,
        AutoUpdater updater,
        VelopackUpdateClient client)
    {
        _localization = localization;
        _dates = dates;
        _gate = gate;
        _updater = updater;
        _client = client;
        CheckCommand = new AsyncRelayCommand(() => RunAsync(UpdateTrigger.Manual));
        _timer.Tick += (_, _) => _ = RunAsync(UpdateTrigger.Periodic);

        updater.Changed += (_, _) => Refresh();
        gate.Changed += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            Refresh();
            if (gate.UpdateRequired)
            {
                _ = RunAsync(UpdateTrigger.Required);
            }
        });
    }

    public static Version CurrentVersion => typeof(UpdateViewModel).Assembly.GetName().Version ?? new Version(0, 0, 0);

    public string HeaderText => Text("Update.Header");

    public string VersionText => string.Format(Text("Update.Version"), CurrentVersion.ToString(3));

    public string CheckText => Text("Update.Check");

    public string ChannelText => string.Format(
        Text("Update.Channel"),
        _updater.State == UpdateState.NotInstalled ? "—" : _client.CurrentChannel ?? "—");

    public string LastCheckText => string.Format(
        Text("Update.LastCheck"),
        _updater.LastCheck is { } time ? _dates.FormatDateTime(time) : Text("Update.Never"));

    public IAsyncRelayCommand CheckCommand { get; }

    /// <summary>What the updater is doing; empty before the first check.</summary>
    public string Message => _updater.State switch
    {
        UpdateState.Idle => string.Empty,
        var state => Text($"Update.State.{state}"),
    };

    public bool IsWorking => _updater.State is UpdateState.Checking or UpdateState.Downloading;

    /// <summary>A notice only: a download or restart is under way, or this version is too old.</summary>
    public bool ShowBanner => _gate.UpdateRequired
        || _updater.State is UpdateState.Downloading or UpdateState.Restarting;

    public string BannerText => _gate.UpdateRequired ? Text("Update.Required") : Message;

    /// <summary>The startup check; also starts the timer. Call on the UI thread.</summary>
    public Task StartAsync() => RunAsync(UpdateTrigger.Startup);

    private async Task RunAsync(UpdateTrigger trigger)
    {
        _timer.Stop();

        // Never throws for a failed update: the updater logs it and shortens the delay.
        await _updater.RunAsync(trigger);

        // Restarted, so that overlapping runs leave one pending tick.
        _timer.Stop();
        _timer.Interval = _updater.NextDelay;
        _timer.Start();
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(ChannelText));
        OnPropertyChanged(nameof(LastCheckText));
        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(IsWorking));
        OnPropertyChanged(nameof(ShowBanner));
        OnPropertyChanged(nameof(BannerText));
    }

    private string Text(string key) => _localization.GetString(key);
}

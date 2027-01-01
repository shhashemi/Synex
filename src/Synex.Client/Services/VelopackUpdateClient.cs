using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using Synex.Core.Updates;
using Synex.Shared.Updates;
using Velopack;

namespace Synex.Client.Services;

/// <summary>
/// <see cref="IUpdateClient"/> over Velopack, reading the server's release feed.
/// Installs per user, so no admin rights are needed. Use from the UI thread.
/// </summary>
public sealed class VelopackUpdateClient : IUpdateClient
{
    private readonly ActivityTracker _activity;
    private readonly ILogger<VelopackUpdateClient> _logger;
    private readonly Lazy<Manager> _manager;
    private UpdateInfo? _found;
    private VelopackAsset? _downloaded;
    private DispatcherTimer? _restart;

    public VelopackUpdateClient(Uri serverAddress, ActivityTracker activity, ILogger<VelopackUpdateClient> logger)
    {
        _activity = activity;
        _logger = logger;
        _manager = new(() => new Manager(new Uri(serverAddress, UpdateRoutes.Feed.TrimStart('/')).AbsoluteUri));
    }

    public bool IsInstalled => _manager.Value.IsInstalled;

    /// <summary>The release channel this copy was installed from.</summary>
    public string? CurrentChannel => _manager.Value.CurrentChannel;

    public string? PendingVersion => Ready?.Version.ToString();

    private VelopackAsset? Ready => _downloaded ?? _manager.Value.UpdatePendingRestart;

    public async Task<string?> CheckAsync(CancellationToken cancellationToken)
    {
        _found = await _manager.Value.CheckForUpdatesAsync();
        return _found?.TargetFullRelease.Version.ToString();
    }

    public async Task DownloadAsync(CancellationToken cancellationToken)
    {
        if (_found is not { } update)
        {
            throw new InvalidOperationException("Check for an update before downloading it.");
        }

        await _manager.Value.DownloadUpdatesAsync(update, cancelToken: cancellationToken);
        _downloaded = update.TargetFullRelease;
    }

    /// <summary>
    /// Restarts on a later timer tick, once no work is running and no dialog is open.
    /// Never inside the caller, which may still have something to save.
    /// </summary>
    public void ApplyAndRestart()
    {
        if (_restart is not null)
        {
            return;
        }

        _restart = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(1) };
        _restart.Tick += (_, _) =>
        {
            if (_activity.IsBusy || IsDialogOpen())
            {
                return;
            }

            _restart?.Stop();
            _restart = null;
            try
            {
                _manager.Value.ApplyUpdatesAndRestart(Ready);
            }
            catch (Exception ex)
            {
                // Only the type: messages may contain local paths. The exit installs it instead.
                _logger.LogWarning("Installing an update failed: {Error}.", ex.GetType().Name);
            }
        };
        _restart.Start();
    }

    public void ApplyOnExit()
    {
        if (Ready is { } asset)
        {
            _manager.Value.WaitExitThenApplyUpdates(asset, silent: true, restart: false);
        }
    }

    private static bool IsDialogOpen() =>
        ComponentDispatcher.IsThreadModal
        || Application.Current.Windows.OfType<Window>().Count(window => window.IsVisible) > 1;

    // Velopack keeps the channel protected.
    private sealed class Manager(string url) : UpdateManager(url)
    {
        public string? CurrentChannel => Channel;
    }
}

using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;

namespace Synex.Client.Services;

/// <summary>
/// Last-resort error handling: logs the full exception and shows a Persian
/// message with the log file path. Deliberately independent of the DI
/// container, so it also works when startup itself fails.
/// </summary>
public sealed class CrashReporter
{
    private readonly Application _app;
    private readonly ILogger _logger;
    private readonly ILocalizationService _localization = new PersianLocalizationService();
    private readonly string _logPath;
    private int _dialogOpen;

    public CrashReporter(Application app, ILogger logger, string logPath)
    {
        _app = app;
        _logger = logger;
        _logPath = logPath;
    }

    /// <summary>Subscribes to the three process-wide exception events.</summary>
    public void Attach()
    {
        _app.DispatcherUnhandledException += OnDispatcherException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    /// <summary>Reports an error after which the app cannot continue, then exits with code 1.</summary>
    public void Fail(Exception exception, string source)
    {
        _logger.LogCritical(exception, "Fatal error ({Source}).", source);

        // While the dialog is open, further errors are only logged.
        if (ShowDialog())
        {
            _app.Shutdown(1);
        }
    }

    private void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Handled so the dialog can be shown; the app then exits, because the
        // UI state is unknown and a layout error would otherwise repeat.
        e.Handled = true;
        Fail(e.Exception, "dispatcher");
    }

    private void OnDomainException(object sender, UnhandledExceptionEventArgs e)
    {
        // The runtime terminates the process after this handler returns.
        _logger.LogCritical(e.ExceptionObject as Exception, "Unhandled exception: {Error}", e.ExceptionObject);
        ShowDialog();
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger.LogError(e.Exception, "Unobserved task exception.");
        e.SetObserved();

        // Raised on the finalizer thread, which must not be blocked by a dialog.
        _app.Dispatcher.BeginInvoke(() => ShowDialog());
    }

    /// <summary>Returns false if a dialog is already open.</summary>
    private bool ShowDialog()
    {
        if (Interlocked.Exchange(ref _dialogOpen, 1) == 1)
        {
            return false;
        }

        MessageBox.Show(
            $"{_localization.GetString("Error.Message")}{Environment.NewLine}{_logPath}",
            _localization.GetString("Error.Title"),
            MessageBoxButton.OK,
            MessageBoxImage.Error,
            MessageBoxResult.OK,
            MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        Interlocked.Exchange(ref _dialogOpen, 0);
        return true;
    }
}

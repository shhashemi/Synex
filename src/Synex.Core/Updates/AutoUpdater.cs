namespace Synex.Core.Updates;

public enum UpdateState
{
    Idle,
    NotInstalled,
    Checking,
    Downloading,
    UpToDate,
    ReadyOnExit,
    Restarting,
    Failed,
}

public enum UpdateTrigger
{
    /// <summary>App start: restarts into the new version if nothing is in progress.</summary>
    Startup,

    /// <summary>Background timer: installs on exit.</summary>
    Periodic,

    /// <summary>The "check now" button: installs on exit and asks nothing.</summary>
    Manual,

    /// <summary>Below the server's minimum version: restarts as soon as nothing is in progress.</summary>
    Required,
}

/// <summary>
/// Installs updates without asking: decides when to check, download and restart.
/// Failures are reported to <c>logFailure</c> and retried with a growing delay;
/// they never reach the caller. Use from one thread (the UI thread).
/// </summary>
public sealed class AutoUpdater
{
    /// <summary>Time between background checks.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromHours(4);

    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromHours(1),
    ];

    private readonly IUpdateClient _client;
    private readonly ActivityTracker _activity;
    private readonly TimeProvider _time;
    private readonly Action<Exception> _logFailure;
    private readonly TimeSpan _checkTimeout;
    private Task _running = Task.CompletedTask;
    private bool _restartWanted;
    private bool _required;
    private bool _ready;
    private int _failures;

    public AutoUpdater(
        IUpdateClient client,
        ActivityTracker activity,
        TimeProvider time,
        Action<Exception> logFailure,
        TimeSpan? checkTimeout = null)
    {
        _client = client;
        _activity = activity;
        _time = time;
        _logFailure = logFailure;
        _checkTimeout = checkTimeout ?? TimeSpan.FromSeconds(10);
        activity.Idle += (_, _) =>
        {
            // Only a required update restarts later; others wait for the exit.
            if (_required && _ready)
            {
                Restart();
            }
        };
    }

    public UpdateState State { get; private set; }

    /// <summary>The version being downloaded or waiting to be installed.</summary>
    public string? NewVersion { get; private set; }

    public DateTimeOffset? LastCheck { get; private set; }

    /// <summary>How long the timer should wait before the next check.</summary>
    public TimeSpan NextDelay => _failures == 0
        ? Interval
        : RetryDelays[Math.Min(_failures, RetryDelays.Length) - 1];

    public event EventHandler? Changed;

    /// <summary>Checks and downloads. A call during a running one joins it.</summary>
    public Task RunAsync(UpdateTrigger trigger, CancellationToken cancellationToken = default)
    {
        _required |= trigger == UpdateTrigger.Required;
        _restartWanted |= trigger is UpdateTrigger.Startup or UpdateTrigger.Required;

        if (_running.IsCompleted)
        {
            _running = RunCoreAsync(cancellationToken);
        }

        return _running;
    }

    /// <summary>Call while the app exits; installs a downloaded version afterwards.</summary>
    public void OnExit()
    {
        if (!_ready)
        {
            return;
        }

        try
        {
            _client.ApplyOnExit();
        }
        catch (Exception ex)
        {
            _logFailure(ex);
        }
    }

    private async Task RunCoreAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!_client.IsInstalled)
            {
                Set(UpdateState.NotInstalled);
                return;
            }

            if (!_ready && _client.PendingVersion is { } pending)
            {
                NewVersion = pending;
                _ready = true;
            }

            if (!_ready)
            {
                Set(UpdateState.Checking);
                var found = await _client.CheckAsync(cancellationToken)
                    .WaitAsync(_checkTimeout, _time, cancellationToken);
                LastCheck = _time.GetUtcNow();
                _failures = 0;

                if (found is null)
                {
                    Set(UpdateState.UpToDate);
                    return;
                }

                NewVersion = found;
                Set(UpdateState.Downloading);
                await _client.DownloadAsync(cancellationToken);
                _ready = true;
            }

            // A required update stays required across retries by the timer.
            if ((_restartWanted || _required) && !_activity.IsBusy)
            {
                Restart();
            }
            else
            {
                Set(UpdateState.ReadyOnExit);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Set(UpdateState.Idle);
        }
        catch (Exception ex)
        {
            _failures++;
            _logFailure(ex);
            Set(UpdateState.Failed);
        }
        finally
        {
            _restartWanted = false;
        }
    }

    private void Restart()
    {
        if (State == UpdateState.Restarting)
        {
            return;
        }

        Set(UpdateState.Restarting);
        try
        {
            _client.ApplyAndRestart();
        }
        catch (Exception ex)
        {
            // Still downloaded, so the exit installs it.
            _logFailure(ex);
            Set(UpdateState.ReadyOnExit);
        }
    }

    private void Set(UpdateState state)
    {
        State = state;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

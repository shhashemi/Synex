using Synex.Core.Updates;
using Xunit;

namespace Synex.Tests.Updates;

public sealed class AutoUpdaterTests
{
    private readonly FakeClient _client = new();
    private readonly ActivityTracker _activity = new();
    private readonly List<Exception> _failures = [];

    private AutoUpdater Create(TimeSpan? timeout = null) =>
        new(_client, _activity, TimeProvider.System, _failures.Add, timeout);

    [Fact]
    public async Task Startup_downloads_and_restarts_when_nothing_is_in_progress()
    {
        var updater = Create();

        await updater.RunAsync(UpdateTrigger.Startup);

        Assert.Equal(1, _client.Downloads);
        Assert.Equal(1, _client.Restarts);
        Assert.Equal(UpdateState.Restarting, updater.State);
    }

    [Theory]
    [InlineData(UpdateTrigger.Periodic)]
    [InlineData(UpdateTrigger.Manual)]
    public async Task Background_checks_install_on_exit_only(UpdateTrigger trigger)
    {
        var updater = Create();

        await updater.RunAsync(trigger);

        Assert.Equal(UpdateState.ReadyOnExit, updater.State);
        Assert.Equal(0, _client.Restarts);
        Assert.Equal(0, _client.ExitApplies);

        updater.OnExit();

        Assert.Equal(1, _client.ExitApplies);
    }

    [Fact]
    public async Task Startup_never_restarts_during_work_even_afterwards()
    {
        var updater = Create();

        using (_activity.Begin())
        {
            await updater.RunAsync(UpdateTrigger.Startup);
        }

        Assert.Equal(0, _client.Restarts);
        Assert.Equal(UpdateState.ReadyOnExit, updater.State);
    }

    [Fact]
    public async Task Required_update_restarts_once_the_work_ends()
    {
        var updater = Create();
        var apply = _activity.Begin();
        var dialog = _activity.Begin();

        await updater.RunAsync(UpdateTrigger.Required);
        apply.Dispose();

        Assert.Equal(0, _client.Restarts);

        dialog.Dispose();

        Assert.Equal(1, _client.Restarts);
    }

    [Fact]
    public async Task A_version_downloaded_earlier_is_installed_without_a_new_check()
    {
        _client.PendingVersion = "2.0.0";

        await Create().RunAsync(UpdateTrigger.Startup);

        Assert.Equal(0, _client.Checks);
        Assert.Equal(1, _client.Restarts);
    }

    [Fact]
    public async Task A_build_that_is_not_installed_does_nothing()
    {
        _client.IsInstalled = false;
        var updater = Create();

        await updater.RunAsync(UpdateTrigger.Startup);

        Assert.Equal(UpdateState.NotInstalled, updater.State);
        Assert.Equal(0, _client.Checks);
    }

    [Fact]
    public async Task Failures_are_logged_and_retried_with_a_growing_delay()
    {
        _client.Fails = true;
        var updater = Create();

        await updater.RunAsync(UpdateTrigger.Periodic);
        var first = updater.NextDelay;
        await updater.RunAsync(UpdateTrigger.Periodic);

        Assert.Equal(UpdateState.Failed, updater.State);
        Assert.Equal(2, _failures.Count);
        Assert.True(first < updater.NextDelay);

        _client.Fails = false;
        _client.Found = null;
        await updater.RunAsync(UpdateTrigger.Periodic);

        Assert.Equal(UpdateState.UpToDate, updater.State);
        Assert.Equal(AutoUpdater.Interval, updater.NextDelay);
        Assert.NotNull(updater.LastCheck);
    }

    [Fact]
    public async Task A_required_update_restarts_after_a_failed_check_is_retried()
    {
        _client.Fails = true;
        var updater = Create();
        await updater.RunAsync(UpdateTrigger.Required);
        _client.Fails = false;

        await updater.RunAsync(UpdateTrigger.Periodic);

        Assert.Equal(1, _client.Restarts);
    }

    [Fact]
    public async Task A_server_that_does_not_answer_times_out()
    {
        _client.Hangs = true;
        var updater = Create(TimeSpan.FromMilliseconds(20));

        await updater.RunAsync(UpdateTrigger.Startup);

        Assert.Equal(UpdateState.Failed, updater.State);
        Assert.IsType<TimeoutException>(Assert.Single(_failures));
    }

    private sealed class FakeClient : IUpdateClient
    {
        public bool IsInstalled { get; set; } = true;

        public string? PendingVersion { get; set; }

        public string? Found { get; set; } = "2.0.0";

        public bool Fails { get; set; }

        public bool Hangs { get; set; }

        public int Checks { get; private set; }

        public int Downloads { get; private set; }

        public int Restarts { get; private set; }

        public int ExitApplies { get; private set; }

        public Task<string?> CheckAsync(CancellationToken cancellationToken)
        {
            Checks++;
            if (Hangs)
            {
                return new TaskCompletionSource<string?>().Task;
            }

            return Fails
                ? Task.FromException<string?>(new HttpRequestException("offline"))
                : Task.FromResult(Found);
        }

        public Task DownloadAsync(CancellationToken cancellationToken)
        {
            Downloads++;
            return Task.CompletedTask;
        }

        public void ApplyAndRestart() => Restarts++;

        public void ApplyOnExit() => ExitApplies++;
    }
}

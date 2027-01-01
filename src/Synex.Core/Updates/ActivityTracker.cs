namespace Synex.Core.Updates;

/// <summary>
/// Counts the work that a restart must not interrupt: apply, restore, backup
/// and open dialogs. Use from one thread (the UI thread).
/// </summary>
public sealed class ActivityTracker
{
    private int _count;

    public bool IsBusy => _count > 0;

    /// <summary>Raised when the last piece of work ends.</summary>
    public event EventHandler? Idle;

    /// <summary>Marks work as running until the result is disposed.</summary>
    public IDisposable Begin()
    {
        _count++;
        return new Scope(this);
    }

    private void End()
    {
        if (--_count == 0)
        {
            Idle?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class Scope(ActivityTracker owner) : IDisposable
    {
        private ActivityTracker? _owner = owner;

        public void Dispose()
        {
            _owner?.End();
            _owner = null;
        }
    }
}

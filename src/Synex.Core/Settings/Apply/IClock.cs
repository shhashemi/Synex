namespace Synex.Core.Settings.Apply;

/// <summary>
/// The only source of "now" <see cref="ApplyExecutor"/> uses, so backup
/// folder names (which are timestamped) are deterministic and testable.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

/// <summary>A fixed point in time, for tests that need a predictable backup folder name.</summary>
public sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; } = now;
}

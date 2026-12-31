using Synex.Core.Online;
using Xunit;

namespace Synex.Tests.Online;

public sealed class AccountSlotsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "synex-slot-tests-" + Guid.NewGuid().ToString("N"));
    private readonly Clock _clock = new();

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private AccountSlots Slots() => new(Path.Combine(_directory, "account-slots.json"), _clock);

    [Fact]
    public void LimitIsPerGame_AndRemembered()
    {
        Assert.True(Slots().TryUse("cs2", "first", 2));
        Assert.True(Slots().TryUse("cs2", "second", 2));
        Assert.False(Slots().TryUse("cs2", "third", 2));
        Assert.True(Slots().TryUse("cs2", "first", 2));
        Assert.True(Slots().TryUse("r6", "third", 2));
    }

    [Fact]
    public void UnusedSlot_IsReleased()
    {
        Slots().TryUse("cs2", "first", 1);
        _clock.Now += AccountSlots.ReleaseAfter;

        Assert.True(Slots().TryUse("cs2", "second", 1));
    }

    [Fact]
    public void LoweredLimit_KeepsOnlyTheEarliestAccounts()
    {
        Slots().TryUse("cs2", "first", 3);
        Slots().TryUse("cs2", "second", 3);

        Assert.False(Slots().TryUse("cs2", "second", 1));
        Assert.True(Slots().TryUse("cs2", "first", 1));
    }

    [Fact]
    public void StoredFile_HasNoAccountIds()
    {
        Slots().TryUse("cs2", "123456789", 1);

        Assert.DoesNotContain("123456789", File.ReadAllText(Path.Combine(_directory, "account-slots.json")));
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

using Synex.Core.Accounts;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Accounts;

public sealed class AccountNicknamesTests : IDisposable
{
    private const KnownRootKind Kind = KnownRootKind.UbisoftR6Documents;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "synex-nicknames-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Nickname_is_trimmed_and_survives_a_restart()
    {
        Assert.True(new AccountNicknames(_directory).Set(Kind, "id-1", "  اکانت اصلی "));

        var reopened = new AccountNicknames(_directory);
        Assert.Equal("اکانت اصلی", reopened.Get(Kind, "id-1"));
        Assert.Null(reopened.Get(Kind, "id-2"));
        Assert.Null(reopened.Get(KnownRootKind.SteamUserData, "id-1"));
    }

    [Fact]
    public void Blank_nickname_removes_only_that_account()
    {
        var names = new AccountNicknames(_directory);
        names.Set(Kind, "id-1", "one");
        names.Set(Kind, "id-2", "two");

        names.Set(Kind, "id-1", "  ");

        Assert.Null(names.Get(Kind, "id-1"));
        Assert.Equal("two", names.Get(Kind, "id-2"));
    }

    [Fact]
    public void Nickname_wins_over_the_steam_name()
    {
        const KnownRootKind steam = KnownRootKind.SteamUserData;
        var steamNames = new Dictionary<string, string> { ["76561198083722517"] = "Persona" };
        var names = new AccountNicknames(_directory);

        Assert.Equal("Persona", names.Identify(steam, "123456789", steamNames).Title);

        names.Set(steam, "123456789", "Main");

        var identity = names.Identify(steam, "123456789", steamNames);
        Assert.Equal("Main", identity.Title);
        Assert.Equal("123456789", identity.Subtitle);
    }

    [Fact]
    public void Damaged_file_reads_as_empty_and_is_replaced_on_save()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "account-nicknames.json"), "not json");
        var names = new AccountNicknames(_directory);

        Assert.Null(names.Get(Kind, "id-1"));
        Assert.True(names.Set(Kind, "id-1", "one"));
        Assert.Equal("one", names.Get(Kind, "id-1"));
    }
}

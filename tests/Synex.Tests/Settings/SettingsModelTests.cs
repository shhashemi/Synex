using Synex.Core.Settings;
using Xunit;

namespace Synex.Tests.Settings;

public class SettingsModelTests
{
    private static readonly DocumentKind Kind = new("cs2.user_keys");

    [Fact]
    public void SettingId_Is_Stable_For_Same_Kind_And_Path()
    {
        var path = new SettingPath("keys", "attack");

        var first = SettingId.Create(Kind, path);
        var second = SettingId.Create(Kind, path);

        Assert.Equal(first, second);
        Assert.Equal("cs2.user_keys::keys.attack", first.Value);
    }

    [Fact]
    public void SettingId_Differs_For_Different_Paths()
    {
        var attack = SettingId.Create(Kind, new SettingPath("keys", "attack"));
        var jump = SettingId.Create(Kind, new SettingPath("keys", "jump"));

        Assert.NotEqual(attack, jump);
    }

    [Fact]
    public void SettingPath_Parse_Round_Trips_ToString()
    {
        var path = new SettingPath("video", "resolution", "width");

        var parsed = SettingPath.Parse(path.ToString());

        Assert.Equal(path, parsed);
        Assert.Equal("video.resolution.width", path.ToString());
    }

    [Fact]
    public void SettingsDocument_Looks_Up_Entries_By_Id_And_Path()
    {
        var path = new SettingPath("mouse", "sensitivity");
        var entry = new SettingEntry(Kind, path, "2.5");

        var document = SettingsDocument.Create(Kind, [entry]);

        Assert.True(document.TryGetByPath(path, out var byPath));
        Assert.Same(entry, byPath);

        Assert.True(document.TryGetById(entry.Id, out var byId));
        Assert.Same(entry, byId);

        Assert.Null(document.GetByPathOrDefault(new SettingPath("mouse", "unknown")));
    }

    [Fact]
    public void SettingsDocument_Rejects_Duplicate_Paths()
    {
        var path = new SettingPath("mouse", "sensitivity");
        var first = new SettingEntry(Kind, path, "2.5");
        var second = new SettingEntry(Kind, path, "3.0");

        Assert.Throws<ArgumentException>(() => SettingsDocument.Create(Kind, [first, second]));
    }

    [Fact]
    public void SettingsDocument_Rejects_Entries_From_Another_Document_Kind()
    {
        var mismatched = new SettingEntry(new DocumentKind("r6.game_settings"), new SettingPath("audio", "volume"), "1.0");

        Assert.Throws<ArgumentException>(() => SettingsDocument.Create(Kind, [mismatched]));
    }

    [Fact]
    public void WithRawValue_Keeps_Same_Id_But_New_Value()
    {
        var entry = new SettingEntry(Kind, new SettingPath("video", "fps_max"), "144");

        var updated = entry.WithRawValue("240");

        Assert.Equal(entry.Id, updated.Id);
        Assert.Equal("240", updated.RawValue);
        Assert.Equal("144", entry.RawValue);
    }
}

using Synex.Core.Settings;
using Synex.Core.Settings.Selection;
using Xunit;

namespace Synex.Tests.Settings.Selection;

public class SettingsDiffEngineTests
{
    private static readonly DocumentKind Kind = new("cs2.video");

    private static SettingId Id(string path) => SettingId.Create(Kind, SettingPath.Parse(path));

    private static SettingEntry Entry(string path, string value) => new(Kind, SettingPath.Parse(path), value);

    [Fact]
    public void Diff_Reports_Changed_Added_Removed_And_Unchanged()
    {
        var current = new[]
        {
            Entry("video.width", "1920"),
            Entry("video.fps_cap", "60"),
            Entry("video.vsync", "1"),
        };

        var target = new[]
        {
            Entry("video.width", "2560"), // changed
            Entry("video.vsync", "1"),    // unchanged
            Entry("video.hdr", "1"),      // added (not in current)
        };

        var selection = SettingsSelection.Empty.WithSelected(
        [
            Id("video.width"),
            Id("video.fps_cap"),
            Id("video.vsync"),
            Id("video.hdr"),
        ]);

        var diff = SettingsDiffEngine.Diff(current, target, selection).ToDictionary(d => d.Id);

        Assert.Equal(SettingDiffStatus.Changed, diff[Id("video.width")].Status);
        Assert.Equal("1920", diff[Id("video.width")].CurrentValue);
        Assert.Equal("2560", diff[Id("video.width")].NewValue);

        Assert.Equal(SettingDiffStatus.Removed, diff[Id("video.fps_cap")].Status);
        Assert.Equal("60", diff[Id("video.fps_cap")].CurrentValue);
        Assert.Null(diff[Id("video.fps_cap")].NewValue);

        Assert.Equal(SettingDiffStatus.Unchanged, diff[Id("video.vsync")].Status);

        Assert.Equal(SettingDiffStatus.Added, diff[Id("video.hdr")].Status);
        Assert.Null(diff[Id("video.hdr")].CurrentValue);
        Assert.Equal("1", diff[Id("video.hdr")].NewValue);
    }

    [Fact]
    public void Diff_Ignores_Settings_Outside_The_Selection_Even_If_Their_Value_Differs()
    {
        var current = new[] { Entry("video.width", "1920") };
        var target = new[] { Entry("video.width", "2560") };

        var diff = SettingsDiffEngine.Diff(current, target, SettingsSelection.Empty);

        Assert.Empty(diff);
    }

    [Fact]
    public void Diff_Result_Count_Matches_Selection_Size()
    {
        var current = new[] { Entry("video.width", "1920") };
        var target = new[] { Entry("video.width", "1920") };

        var selection = SettingsSelection.Empty.WithSelected(Id("video.width"));

        var diff = SettingsDiffEngine.Diff(current, target, selection);

        Assert.Single(diff);
        Assert.Equal(SettingDiffStatus.Unchanged, diff[0].Status);
    }
}

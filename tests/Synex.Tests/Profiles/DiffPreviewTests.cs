using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Selection;
using Xunit;

namespace Synex.Tests.Profiles;

public sealed class DiffPreviewTests
{
    [Fact]
    public void Build_CountsChangedMissingAndUnchanged_OnlyForSelectedSettings()
    {
        var profile = new[] { Entry("same", "1"), Entry("changed", "2"), Entry("missing", "3"), Entry("off", "4") };
        var current = new[] { Entry("same", "1"), Entry("changed", "9"), Entry("off", "9"), Entry("extra", "9") };
        var selection = SettingsSelection.Of(profile.Take(3).Select(e => e.Entry.Id));

        var preview = DiffPreview.Build(profile, current, selection);

        Assert.Equal(1, preview.UnchangedCount);
        Assert.Equal(1, preview.ChangedCount);
        Assert.Equal(1, preview.MissingCount);
        Assert.Equal(new[] { "2", "3" }, preview.Items.Select(i => i.NewValue));
        Assert.Equal(new[] { "9", null }, preview.Items.Select(i => i.CurrentValue));
    }

    private static ClassifiedSettingEntry Entry(string key, string value) => new(
        new SettingEntry(new DocumentKind("r6.a"), new SettingPath("S", key), value), null);
}

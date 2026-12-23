using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Selection;
using Xunit;

namespace Synex.Tests.Settings.Selection;

public class SettingsSelectionTests
{
    private static readonly DocumentKind Kind = new("cs2.video");

    private static SettingId Id(string path) => SettingId.Create(Kind, SettingPath.Parse(path));

    [Fact]
    public void Empty_Has_Nothing_Selected()
    {
        var selection = SettingsSelection.Empty;

        Assert.Equal(0, selection.Count);
        Assert.False(selection.IsSelected(Id("video.width")));
    }

    [Fact]
    public void WithSelected_And_WithDeselected_Toggle_One_Id()
    {
        var id = Id("video.width");
        var selection = SettingsSelection.Empty.WithSelected(id);

        Assert.True(selection.IsSelected(id));

        selection = selection.WithDeselected(id);

        Assert.False(selection.IsSelected(id));
    }

    [Fact]
    public void WithSelected_Many_And_WithDeselected_Many_Work_In_Bulk()
    {
        var width = Id("video.width");
        var height = Id("video.height");

        var selection = SettingsSelection.Empty.WithSelected([width, height]);

        Assert.True(selection.IsSelected(width));
        Assert.True(selection.IsSelected(height));

        selection = selection.WithDeselected([width]);

        Assert.False(selection.IsSelected(width));
        Assert.True(selection.IsSelected(height));
    }

    [Fact]
    public void ToIdStrings_And_FromIdStrings_Round_Trip()
    {
        var selection = SettingsSelection.Empty.WithSelected([Id("video.width"), Id("video.height")]);

        var serialized = selection.ToIdStrings();
        var restored = SettingsSelection.FromIdStrings(serialized);

        Assert.True(restored.IsSelected(Id("video.width")));
        Assert.True(restored.IsSelected(Id("video.height")));
        Assert.Equal(2, restored.Count);
    }

    private static ClassifiedSettingEntry Classified(string path, SettingCategory category, string value = "1") =>
        new(new SettingEntry(Kind, SettingPath.Parse(path), value), new CatalogEntry(Id(path), path, category));

    [Fact]
    public void Build_Computes_All_None_And_Partial_Category_States()
    {
        var entries = new[]
        {
            Classified("video.width", SettingCategory.Video),
            Classified("video.height", SettingCategory.Video),
            Classified("audio.master_volume", SettingCategory.Audio),
        };

        var selection = SettingsSelection.Empty.WithSelected(Id("video.width"));

        var tree = SettingSelectionTree.Build(entries, selection);

        var video = tree.Categories.Single(c => c.Category == SettingCategory.Video);
        var audio = tree.Categories.Single(c => c.Category == SettingCategory.Audio);

        Assert.Equal(TriState.Partial, video.State);
        Assert.Equal(TriState.None, audio.State);
        Assert.Equal(TriState.Partial, tree.OverallState);
    }

    [Fact]
    public void Build_Reports_All_When_Every_Leaf_In_A_Category_Is_Selected()
    {
        var entries = new[]
        {
            Classified("video.width", SettingCategory.Video),
            Classified("video.height", SettingCategory.Video),
        };

        var tree = SettingSelectionTree.Build(entries, SettingsSelection.Empty);
        var allIds = tree.IdsInCategory(SettingCategory.Video).ToList();
        var selection = SettingsSelection.Empty.WithSelected(allIds);

        var fullTree = SettingSelectionTree.Build(entries, selection);

        Assert.Equal(TriState.All, fullTree.Categories.Single().State);
        Assert.Equal(TriState.All, fullTree.OverallState);
    }

    [Fact]
    public void Categories_Appear_In_The_Fixed_Display_Order_Skipping_Empty_Ones()
    {
        var entries = new[]
        {
            Classified("audio.master_volume", SettingCategory.Audio),
            Classified("video.width", SettingCategory.Video),
        };

        var tree = SettingSelectionTree.Build(entries, SettingsSelection.Empty);

        Assert.Equal([SettingCategory.Video, SettingCategory.Audio], tree.Categories.Select(c => c.Category));
    }
}

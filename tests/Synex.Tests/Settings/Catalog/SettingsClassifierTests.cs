using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Xunit;

namespace Synex.Tests.Settings.Catalog;

public class SettingsClassifierTests
{
    private static readonly DocumentKind Kind = new("cs2.video");

    private static SettingId Id(string path) => SettingId.Create(Kind, SettingPath.Parse(path));

    [Fact]
    public void Classify_Marks_Cataloged_Entries_As_Known_With_Their_Metadata()
    {
        var catalog = SettingsCatalog.Create(
        [
            new CatalogEntry(Id("video.resolution_width"), "عرض تصویر", SettingCategory.Video, isMachineSpecific: true, description: "عرض تصویر بر حسب پیکسل"),
        ]);

        var document = SettingsDocument.Create(Kind,
        [
            new SettingEntry(Kind, SettingPath.Parse("video.resolution_width"), "1920"),
        ]);

        var classified = SettingsClassifier.Classify(document, catalog);

        Assert.Single(classified);
        var result = classified[0];
        Assert.True(result.IsKnown);
        Assert.Equal("عرض تصویر", result.Label);
        Assert.Equal(SettingCategory.Video, result.Category);
        Assert.True(result.IsMachineSpecific);
        Assert.Equal("1920", result.Entry.RawValue);
    }

    [Fact]
    public void Classify_Falls_Back_To_Other_For_Unknown_Entries()
    {
        var document = SettingsDocument.Create(Kind,
        [
            new SettingEntry(Kind, SettingPath.Parse("video.some_new_convar"), "1"),
        ]);

        var classified = SettingsClassifier.Classify(document, SettingsCatalog.Empty);

        Assert.Single(classified);
        var result = classified[0];
        Assert.False(result.IsKnown);
        Assert.Null(result.Label);
        Assert.Equal(SettingCategory.Other, result.Category);
        Assert.False(result.IsMachineSpecific);
    }

    [Fact]
    public void Classify_Across_Several_Documents_Preserves_Per_Document_Order()
    {
        var videoDoc = SettingsDocument.Create(Kind,
        [
            new SettingEntry(Kind, SettingPath.Parse("video.width"), "1920"),
            new SettingEntry(Kind, SettingPath.Parse("video.height"), "1080"),
        ]);

        var audioKind = new DocumentKind("cs2.audio");
        var audioDoc = SettingsDocument.Create(audioKind,
        [
            new SettingEntry(audioKind, SettingPath.Parse("audio.master_volume"), "80"),
        ]);

        var classified = SettingsClassifier.Classify([videoDoc, audioDoc], SettingsCatalog.Empty);

        Assert.Equal(3, classified.Count);
        Assert.Equal("1920", classified[0].Entry.RawValue);
        Assert.Equal("1080", classified[1].Entry.RawValue);
        Assert.Equal("80", classified[2].Entry.RawValue);
    }

    [Fact]
    public void SettingsCatalog_Create_Rejects_Duplicate_Ids()
    {
        var id = Id("video.width");

        Assert.Throws<ArgumentException>(() => SettingsCatalog.Create(
        [
            new CatalogEntry(id, "عرض ۱", SettingCategory.Video),
            new CatalogEntry(id, "عرض ۲", SettingCategory.Video),
        ]));
    }

    [Fact]
    public void CatalogEntry_Rejects_Empty_Label()
    {
        Assert.Throws<ArgumentException>(() => new CatalogEntry(Id("video.width"), "   ", SettingCategory.Video));
    }
}

using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.KeyValues;
using Xunit;

namespace Synex.Tests.Settings.Catalog;

public class Cs2CatalogTests
{
    private static SettingsCatalog LoadCatalog() => SettingsCatalogLoader.Load(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Catalog", "cs2.json")));

    private static IReadOnlyList<ClassifiedSettingEntry> ClassifySample(string kind, string fileName)
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", "cs2", fileName));
        var document = KeyValuesDocument.Parse(new DocumentKind(kind), text).ToSettingsDocument();

        return SettingsClassifier.Classify(document, LoadCatalog());
    }

    [Fact]
    public void EverySampleKeyBindingIsKnown()
    {
        var results = ClassifySample("cs2.user_keys", "cs2_user_keys_0_slot0.vcfg");

        Assert.NotEmpty(results);
        Assert.All(results, result => Assert.Equal(SettingCategory.KeyBindings, result.Category));
    }

    [Fact]
    public void MouseSensitivityIsKnownAndPlayerNameIsNot()
    {
        var results = ClassifySample("cs2.user_convars", "cs2_user_convars_0_slot0.vcfg");
        var byKey = results.ToDictionary(result => result.Entry.Path.Segments[^1]);

        Assert.Equal(SettingCategory.Mouse, byKey["sensitivity"].Category);
        Assert.False(byKey["name"].IsKnown);
    }

    [Fact]
    public void ResolutionIsMachineSpecificVideoAndVolumeIsNot()
    {
        var video = ClassifySample("cs2.video", "cs2_video.txt")
            .ToDictionary(result => result.Entry.Path.Segments[^1]);
        var machine = ClassifySample("cs2.machine_convars", "cs2_machine_convars.vcfg")
            .ToDictionary(result => result.Entry.Path.Segments[^1]);

        Assert.Equal(SettingCategory.Video, video["setting.defaultres"].Category);
        Assert.True(video["setting.defaultres"].IsMachineSpecific);
        Assert.Equal(SettingCategory.Audio, machine["volume"].Category);
        Assert.False(machine["volume"].IsMachineSpecific);
    }

    [Theory]
    [InlineData("{\"gameId\":\"cs2\",\"entries\":[{\"documentKind\":\"r6.x\",\"path\":[\"a\"],\"label\":\"l\",\"category\":\"Mouse\"}]}")]
    [InlineData("{\"gameId\":\"cs2\",\"entries\":[{\"documentKind\":\"cs2.x\",\"path\":[],\"label\":\"l\",\"category\":\"Mouse\"}]}")]
    [InlineData("not json")]
    public void InvalidCatalogIsRejected(string json)
    {
        Assert.Throws<InvalidDataException>(() => SettingsCatalogLoader.Load(json));
    }
}

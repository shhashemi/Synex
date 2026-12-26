using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Ini;
using Xunit;

namespace Synex.Tests.Settings.Catalog;

public class R6CatalogTests
{
    [Fact]
    public void SampleSettingsAreClassified()
    {
        var catalog = SettingsCatalogLoader.Load(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Catalog", "r6.json")));
        var text = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Samples", "r6", "GameSettings.ini"));
        var document = IniDocument.Parse(new DocumentKind("r6.game_settings"), text).ToSettingsDocument();

        var results = SettingsClassifier.Classify(document, catalog)
            .ToDictionary(result => result.Entry.Path.ToString());

        Assert.Equal(SettingCategory.Mouse, results["INPUT.MouseYawSensitivity"].Category);
        Assert.True(results["DISPLAY_SETTINGS.ResolutionWidth"].IsMachineSpecific);
        Assert.False(results["DISPLAY_SETTINGS.DefaultFOV"].IsMachineSpecific);
        Assert.False(results["AUDIO.AudioOutputDevice"].IsKnown);

        // C8: audio volume is classified, but the device-name settings stay
        // unknown (they are PrivateSettings, enforced in a later step).
        Assert.Equal(SettingCategory.Audio, results["AUDIO.MasterVolume"].Category);
        Assert.True(results["AUDIO.MasterVolume"].IsKnown);
        Assert.False(results["AUDIO.AudioInputVoiceChatDevice"].IsKnown);
        Assert.False(results["AUDIO.AudioOutputVoiceChatDevice"].IsKnown);
    }
}

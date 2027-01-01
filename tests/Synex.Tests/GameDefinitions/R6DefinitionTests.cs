using Synex.Core.GameDefinitions;
using Synex.Core.Settings;
using Synex.Core.Settings.Ini;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.GameDefinitions;

public class R6DefinitionTests
{
    private static GameDefinition Load() => GameDefinitionLoader.LoadAndValidate(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Definitions", "r6.json")));

    [Fact]
    public void DefinitionIsValidAndTargetsGameSettings()
    {
        var definition = Load();
        var file = Assert.Single(definition.Files);

        Assert.Equal(KnownRootKind.UbisoftR6Documents, definition.AccountSource.Kind);
        Assert.Equal(SettingsStorageType.Ini, file.StorageType);
        Assert.Equal("GameSettings.ini", file.RelativePath);
        // Only the game has to be closed, never Ubisoft Connect.
        Assert.Equal(
            ["RainbowSix.exe", "RainbowSix_BE.exe", "RainbowSix_Vulkan.exe", "RainbowSix_DX11.exe"],
            definition.LaunchersToClose.Select(launcher => launcher.ProcessName));
    }

    [Fact]
    public void SampleParsesRoundTripsAndContainsPrivateSettings()
    {
        var file = Assert.Single(Load().Files);
        var text = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Samples", "r6", "GameSettings.ini"));

        var document = IniDocument.Parse(new DocumentKind(file.DocumentKind), text);
        var paths = document.ToSettingsDocument().Entries.Select(entry => entry.Path.ToString()).ToList();

        Assert.Equal(text, document.Render());
        Assert.Contains("DISPLAY_SETTINGS.ResolutionWidth", paths);
        Assert.All(file.PrivateSettings, setting => Assert.Contains(setting, paths));
    }
}

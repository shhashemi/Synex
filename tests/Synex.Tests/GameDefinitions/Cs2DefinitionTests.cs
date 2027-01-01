using Synex.Core.GameDefinitions;
using Synex.Core.Settings;
using Synex.Core.Settings.KeyValues;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.GameDefinitions;

public class Cs2DefinitionTests
{
    private static GameDefinition Load() => GameDefinitionLoader.LoadAndValidate(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Definitions", "cs2.json")));

    [Fact]
    public void DefinitionIsValidAndCoversTheCs2Files()
    {
        var definition = Load();

        Assert.Equal(KnownRootKind.SteamUserData, definition.AccountSource.Kind);
        Assert.Equal(
            ["cs2.user_keys", "cs2.user_convars", "cs2.machine_convars", "cs2.video"],
            definition.Files.Select(file => file.DocumentKind));
        // Only the game has to be closed, never Steam.
        Assert.Equal(["cs2.exe"], definition.LaunchersToClose.Select(launcher => launcher.ProcessName));
    }

    [Fact]
    public void SampleFilesParseAndRoundTrip()
    {
        foreach (var file in Load().Files)
        {
            var text = ReadSample(file);
            var document = KeyValuesDocument.Parse(new DocumentKind(file.DocumentKind), text);

            Assert.NotEmpty(document.ToSettingsDocument().Entries);
            Assert.Equal(text, document.Render());
        }
    }

    [Fact]
    public void PlayerNameIsDeclaredPrivateAndMatchesAParsedPath()
    {
        var file = Load().Files.Single(f => f.DocumentKind == "cs2.user_convars");
        var document = KeyValuesDocument.Parse(new DocumentKind(file.DocumentKind), ReadSample(file));
        var paths = document.ToSettingsDocument().Entries.Select(entry => entry.Path.ToString());

        var privateSetting = Assert.Single(file.PrivateSettings);
        Assert.Equal("config.convars.name", privateSetting);
        Assert.Contains(privateSetting, paths);
    }

    private static string ReadSample(GameFileDefinition file) => File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "Samples", "cs2", Path.GetFileName(file.RelativePath)));
}

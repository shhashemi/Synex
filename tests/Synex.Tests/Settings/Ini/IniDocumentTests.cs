using Synex.Core.Settings;
using Synex.Core.Settings.Ini;
using Xunit;

namespace Synex.Tests.Settings.Ini;

public class IniDocumentTests
{
    private static readonly DocumentKind Kind = new("r6.game_settings");

    private const string Sample =
        "; sample GameSettings.ini\r\n" +
        "GlobalKey=root-value\r\n" +
        "\r\n" +
        "[Audio]\r\n" +
        "; volume in percent\r\n" +
        "MasterVolume=80\r\n" +
        "MusicVolume = 65\r\n" +
        "\r\n" +
        "[Video]\r\n" +
        "ResolutionWidth=1920\r\n" +
        "ResolutionHeight=1080\r\n" +
        "SomeWeirdLineWithoutEquals\r\n";

    [Fact]
    public void Parse_Then_Render_Is_Byte_Identical_When_Unmodified()
    {
        var document = IniDocument.Parse(Kind, Sample);

        Assert.Equal(Sample, document.Render());
    }

    [Fact]
    public void ToSettingsDocument_Exposes_Global_And_Sectioned_Entries()
    {
        var document = IniDocument.Parse(Kind, Sample);
        var settings = document.ToSettingsDocument();

        Assert.True(settings.TryGetByPath(new SettingPath(IniDocument.GlobalSection, "GlobalKey"), out var global));
        Assert.Equal("root-value", global.RawValue);

        Assert.True(settings.TryGetByPath(new SettingPath("Audio", "MasterVolume"), out var master));
        Assert.Equal("80", master.RawValue);

        Assert.True(settings.TryGetByPath(new SettingPath("Video", "ResolutionWidth"), out var width));
        Assert.Equal("1920", width.RawValue);

        // "MusicVolume = 65" keeps the exact raw value text, spacing included.
        Assert.True(settings.TryGetByPath(new SettingPath("Audio", "MusicVolume"), out var music));
        Assert.Equal(" 65", music.RawValue);
    }

    [Fact]
    public void WithUpdatedValues_Changes_Only_Selected_Entries()
    {
        var document = IniDocument.Parse(Kind, Sample);
        var widthId = SettingId.Create(Kind, new SettingPath("Video", "ResolutionWidth"));
        var heightId = SettingId.Create(Kind, new SettingPath("Video", "ResolutionHeight"));

        var updated = document.WithUpdatedValues(new Dictionary<SettingId, string>
        {
            [widthId] = "2560",
            [heightId] = "1440",
        });

        var updatedSettings = updated.ToSettingsDocument();
        Assert.Equal("2560", updatedSettings.GetByPathOrDefault(new SettingPath("Video", "ResolutionWidth"))?.RawValue);
        Assert.Equal("1440", updatedSettings.GetByPathOrDefault(new SettingPath("Video", "ResolutionHeight"))?.RawValue);

        // Untouched entries, comments, blank lines and the malformed line
        // without '=' are preserved exactly.
        Assert.Equal("80", updatedSettings.GetByPathOrDefault(new SettingPath("Audio", "MasterVolume"))?.RawValue);
        Assert.Contains("; sample GameSettings.ini", updated.Render());
        Assert.Contains("SomeWeirdLineWithoutEquals", updated.Render());
    }

    [Fact]
    public void WithUpdatedValues_Ignores_Ids_From_Other_Documents()
    {
        var document = IniDocument.Parse(Kind, Sample);
        var foreignId = SettingId.Create(new DocumentKind("cs2.user_keys"), new SettingPath("keys", "attack"));

        var updated = document.WithUpdatedValues(new Dictionary<SettingId, string> { [foreignId] = "mouse1" });

        Assert.Equal(document.Render(), updated.Render());
    }

    [Fact]
    public void Duplicate_Keys_In_Same_Section_Last_One_Wins_For_Projection()
    {
        const string text = "[Video]\nFpsMax=60\nFpsMax=144\n";
        var document = IniDocument.Parse(Kind, text);

        var settings = document.ToSettingsDocument();

        Assert.Equal("144", settings.GetByPathOrDefault(new SettingPath("Video", "FpsMax"))?.RawValue);
    }

    [Fact]
    public void Parse_Handles_Empty_Text()
    {
        var document = IniDocument.Parse(Kind, string.Empty);

        Assert.Empty(document.Lines);
        Assert.Equal(string.Empty, document.Render());
    }

    [Fact]
    public void Render_Preserves_File_With_No_Trailing_Newline()
    {
        const string text = "[Video]\nFpsMax=60";

        var document = IniDocument.Parse(Kind, text);

        Assert.Equal(text, document.Render());
    }
}

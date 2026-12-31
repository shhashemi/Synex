using Synex.Core.Settings;
using Synex.Core.Settings.KeyValues;
using Xunit;

namespace Synex.Tests.Settings.KeyValues;

public class KeyValuesDocumentTests
{
    private static readonly DocumentKind Kind = new("cs2.user_keys");

    private const string Sample =
        "\"RootKey\"\n" +
        "{\n" +
        "    // a comment\n" +
        "    \"GlobalFlag\"    \"1\"\n" +
        "\n" +
        "    \"weapon_bindings\"\n" +
        "    {\n" +
        "        \"primary_attack\"    \"mouse1\"\n" +
        "        \"secondary_attack\"  \"mouse2\"\n" +
        "    }\n" +
        "}\n";

    [Fact]
    public void Parse_Then_Render_Is_Byte_Identical_When_Unmodified()
    {
        var document = KeyValuesDocument.Parse(Kind, Sample);

        Assert.Equal(Sample, document.Render());
    }

    [Fact]
    public void ToSettingsDocument_Builds_Nested_Paths()
    {
        var document = KeyValuesDocument.Parse(Kind, Sample);
        var settings = document.ToSettingsDocument();

        Assert.True(settings.TryGetByPath(new SettingPath("RootKey", "GlobalFlag"), out var flag));
        Assert.Equal("1", flag.RawValue);

        Assert.True(settings.TryGetByPath(new SettingPath("RootKey", "weapon_bindings", "primary_attack"), out var primary));
        Assert.Equal("mouse1", primary.RawValue);

        Assert.True(settings.TryGetByPath(new SettingPath("RootKey", "weapon_bindings", "secondary_attack"), out var secondary));
        Assert.Equal("mouse2", secondary.RawValue);
    }

    [Fact]
    public void WithUpdatedValues_Changes_Only_Selected_Nested_Entries()
    {
        var document = KeyValuesDocument.Parse(Kind, Sample);
        var primaryId = SettingId.Create(Kind, new SettingPath("RootKey", "weapon_bindings", "primary_attack"));

        var updated = document.WithUpdatedValues(new Dictionary<SettingId, string> { [primaryId] = "mouse4" });
        var updatedSettings = updated.ToSettingsDocument();

        Assert.Equal("mouse4", updatedSettings.GetByPathOrDefault(new SettingPath("RootKey", "weapon_bindings", "primary_attack"))?.RawValue);

        // Sibling, parent flag, comment and indentation are untouched.
        Assert.Equal("mouse2", updatedSettings.GetByPathOrDefault(new SettingPath("RootKey", "weapon_bindings", "secondary_attack"))?.RawValue);
        Assert.Equal("1", updatedSettings.GetByPathOrDefault(new SettingPath("RootKey", "GlobalFlag"))?.RawValue);
        Assert.Contains("// a comment", updated.Render());
        Assert.Contains("    \"secondary_attack\"  \"mouse2\"", updated.Render());
    }

    [Fact]
    public void WithUpdatedValues_Ignores_Ids_From_Other_Documents()
    {
        var document = KeyValuesDocument.Parse(Kind, Sample);
        var foreignId = SettingId.Create(new DocumentKind("r6.game_settings"), new SettingPath("Audio", "MasterVolume"));

        var updated = document.WithUpdatedValues(new Dictionary<SettingId, string> { [foreignId] = "999" });

        Assert.Equal(document.Render(), updated.Render());
    }

    [Fact]
    public void Root_Level_Entry_With_No_Enclosing_Block_Gets_Single_Segment_Path()
    {
        const string text = "\"standalone_key\"    \"42\"\n";
        var document = KeyValuesDocument.Parse(Kind, text);

        var settings = document.ToSettingsDocument();

        Assert.True(settings.TryGetByPath(new SettingPath("standalone_key"), out var entry));
        Assert.Equal("42", entry.RawValue);
    }

    [Fact]
    public void Duplicate_Keys_At_Same_Level_Last_One_Wins_For_Projection()
    {
        const string text = "\"FpsMax\"    \"60\"\n\"FpsMax\"    \"144\"\n";
        var document = KeyValuesDocument.Parse(Kind, text);

        var settings = document.ToSettingsDocument();

        Assert.Equal("144", settings.GetByPathOrDefault(new SettingPath("FpsMax"))?.RawValue);
    }

    [Fact]
    public void Unmatched_Closing_Brace_Does_Not_Throw_And_Is_Preserved()
    {
        const string text = "}\n\"key\"    \"value\"\n";

        var document = KeyValuesDocument.Parse(Kind, text);
        var settings = document.ToSettingsDocument();

        Assert.Equal(text, document.Render());
        Assert.True(settings.TryGetByPath(new SettingPath("key"), out var entry));
        Assert.Equal("value", entry.RawValue);
    }

    [Fact]
    public void Parse_Handles_Empty_Text()
    {
        var document = KeyValuesDocument.Parse(Kind, string.Empty);

        Assert.Empty(document.Lines);
        Assert.Equal(string.Empty, document.Render());
    }
}

using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Synex.Core.Settings.Ini;
using Synex.Core.Settings.KeyValues;
using Synex.Core.Settings.Selection;
using Xunit;

namespace Synex.Tests.Settings.Apply;

public class ApplyPlannerTests
{
    private static readonly DocumentKind IniKind = new("r6.game_settings");
    private static readonly DocumentKind KvKind = new("cs2.user_keys");

    private const string IniSample =
        "; GameSettings.ini\n" +
        "[Audio]\n" +
        "MasterVolume=80\n" +
        "MusicVolume=65\n" +
        "\n" +
        "[Video]\n" +
        "ResolutionWidth=1920\n";

    private const string KvSample =
        "\"weapon_bindings\"\n" +
        "{\n" +
        "    \"primary_attack\"    \"mouse1\"\n" +
        "    \"secondary_attack\"  \"mouse2\"\n" +
        "}\n";

    private static SettingId IniId(string section, string key) =>
        SettingId.Create(IniKind, new SettingPath(section, key));

    private static SettingId KvId(params string[] path) =>
        SettingId.Create(KvKind, new SettingPath(path));

    [Fact]
    public void Plan_Updates_Only_Selected_Values_Across_Multiple_File_Formats()
    {
        var iniDocument = EditableSettingsDocument.FromIni(IniDocument.Parse(IniKind, IniSample));
        var kvDocument = EditableSettingsDocument.FromKeyValues(KeyValuesDocument.Parse(KvKind, KvSample));

        var selection = SettingsSelection.Empty.WithSelected(
        [
            IniId("Audio", "MasterVolume"),
            KvId("weapon_bindings", "primary_attack"),
        ]);

        var targetValues = new Dictionary<SettingId, string>
        {
            [IniId("Audio", "MasterVolume")] = "100",
            [IniId("Audio", "MusicVolume")] = "999", // not selected: must be ignored
            [KvId("weapon_bindings", "primary_attack")] = "mouse4",
            [KvId("weapon_bindings", "secondary_attack")] = "mouse9", // not selected: must be ignored
        };

        var plan = ApplyPlanner.Plan([iniDocument, kvDocument], targetValues, selection);

        Assert.True(plan.HasAnyChanges);
        Assert.Equal(2, plan.Files.Length);

        var iniPlan = plan.Files.Single(f => f.Kind == IniKind);
        Assert.Equal(FilePlanStatus.Modified, iniPlan.Status);
        Assert.Contains("MasterVolume=100", iniPlan.NewText);
        Assert.Contains("MusicVolume=65", iniPlan.NewText); // unselected, unchanged
        Assert.Contains("; GameSettings.ini", iniPlan.NewText); // comment preserved
        Assert.Equal(new[] { IniId("Audio", "MasterVolume") }, iniPlan.ChangedSettingIds.ToArray());

        var kvPlan = plan.Files.Single(f => f.Kind == KvKind);
        Assert.Equal(FilePlanStatus.Modified, kvPlan.Status);
        Assert.Contains("\"primary_attack\"    \"mouse4\"", kvPlan.NewText);
        Assert.Contains("\"secondary_attack\"  \"mouse2\"", kvPlan.NewText); // unselected, unchanged
        Assert.Equal(new[] { KvId("weapon_bindings", "primary_attack") }, kvPlan.ChangedSettingIds.ToArray());
    }

    [Fact]
    public void Plan_Marks_A_File_Unchanged_When_Selected_Values_Already_Match()
    {
        var iniDocument = EditableSettingsDocument.FromIni(IniDocument.Parse(IniKind, IniSample));
        var selection = SettingsSelection.Empty.WithSelected(IniId("Audio", "MasterVolume"));
        var targetValues = new Dictionary<SettingId, string> { [IniId("Audio", "MasterVolume")] = "80" };

        var plan = ApplyPlanner.Plan([iniDocument], targetValues, selection);

        var filePlan = Assert.Single(plan.Files);
        Assert.Equal(FilePlanStatus.Unchanged, filePlan.Status);
        Assert.Empty(filePlan.ChangedSettingIds);
        Assert.Equal(iniDocument.OriginalText, filePlan.NewText);
        Assert.False(plan.HasAnyChanges);
    }

    [Fact]
    public void Plan_Leaves_A_Selected_Setting_Untouched_When_The_Profile_Has_No_Value_For_It()
    {
        var iniDocument = EditableSettingsDocument.FromIni(IniDocument.Parse(IniKind, IniSample));

        // Selected, but absent from the target map (an "Added"/"Removed"-style
        // mismatch per the diff engine) — nothing safe to write.
        var selection = SettingsSelection.Empty.WithSelected(IniId("Audio", "MasterVolume"));
        var targetValues = new Dictionary<SettingId, string>();

        var plan = ApplyPlanner.Plan([iniDocument], targetValues, selection);

        var filePlan = Assert.Single(plan.Files);
        Assert.Equal(FilePlanStatus.Unchanged, filePlan.Status);
        Assert.Equal(iniDocument.OriginalText, filePlan.NewText);
    }

    [Fact]
    public void Plan_With_Empty_Selection_Changes_Nothing()
    {
        var iniDocument = EditableSettingsDocument.FromIni(IniDocument.Parse(IniKind, IniSample));
        var targetValues = new Dictionary<SettingId, string> { [IniId("Audio", "MasterVolume")] = "1" };

        var plan = ApplyPlanner.Plan([iniDocument], targetValues, SettingsSelection.Empty);

        Assert.False(plan.HasAnyChanges);
        Assert.Equal(iniDocument.OriginalText, plan.Files.Single().NewText);
    }
}

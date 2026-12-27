using Synex.Core.Detection;
using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Viewing;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Settings.Viewing;

public sealed class CurrentSettingsTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("synex-view-").FullName;

    [Fact]
    public void Read_ClassifiesExistingFilesAndSkipsMissingOnes()
    {
        File.WriteAllText(Path.Combine(_root, "a.ini"), "[INPUT]\nSensitivity=50\nOther=1\n");
        var definition = Definition("a.ini", "missing.ini");
        var catalog = SettingsCatalog.Create(
        [
            new CatalogEntry(
                SettingId.Create(new DocumentKind("r6.doc0"), new SettingPath("INPUT", "Sensitivity")),
                "حساسیت ماوس",
                SettingCategory.Mouse),
        ]);

        var result = CurrentSettingsReader.Read(definition, Account(), catalog);

        Assert.Empty(result.Failures);
        Assert.Equal(2, result.Entries.Count);
        Assert.Equal(new[] { SettingCategory.Mouse, SettingCategory.Other }, result.Entries.Select(e => e.Category));
    }

    [Theory]
    [InlineData("حساسيت", 1)] // Arabic yeh
    [InlineData("sensitivity ۵۰", 1)]
    [InlineData("other", 1)]
    [InlineData("nothing", 0)]
    [InlineData("", 2)]
    public void Filter_MatchesLabelKeyAndValue(string query, int expected)
    {
        var entries = new[]
        {
            Entry("Sensitivity", "50", "حساسیت ماوس", SettingCategory.Mouse),
            Entry("Other", "1", null, SettingCategory.Other),
        };

        Assert.Equal(expected, SettingsSearch.Filter(entries, null, query).Count());
    }

    [Fact]
    public void Filter_ByCategory()
    {
        var entries = new[]
        {
            Entry("Sensitivity", "50", "حساسیت ماوس", SettingCategory.Mouse),
            Entry("Other", "1", null, SettingCategory.Other),
        };

        var result = Assert.Single(SettingsSearch.Filter(entries, SettingCategory.Mouse, null));

        Assert.Equal("50", result.Entry.RawValue);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private GameAccount Account() => new(KnownRootKind.UbisoftR6Documents, "id", _root);

    private static ClassifiedSettingEntry Entry(string key, string value, string? label, SettingCategory category)
    {
        var entry = new SettingEntry(new DocumentKind("r6.doc0"), new SettingPath("INPUT", key), value);
        return new ClassifiedSettingEntry(
            entry, label is null ? null : new CatalogEntry(entry.Id, label, category));
    }

    private static GameDefinition Definition(params string[] files) => new()
    {
        DefinitionVersion = 1,
        GameId = "r6",
        DisplayName = "R6",
        AccountSource = new AccountSourceDefinition { Kind = KnownRootKind.UbisoftR6Documents },
        Files = files.Select((path, i) => new GameFileDefinition
        {
            DocumentKind = $"r6.doc{i}",
            StorageType = SettingsStorageType.Ini,
            AllowedRoot = KnownRootKind.UbisoftR6Documents,
            RelativePath = path,
        }).ToList(),
    };
}

using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace Synex.Tests;

/// <summary>
/// Game icons are WPF resources named after the game id. Files are read as
/// text because WPF cannot run on the Linux test job.
/// </summary>
public class GameIconTests
{
    [Fact]
    public void Every_defined_game_has_a_bundled_icon()
    {
        var definitions = Directory.GetFiles(Path.Combine(RepositoryRoot(), "data", "definitions"), "*.json");

        Assert.NotEmpty(definitions);
        foreach (var file in definitions)
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file));
            var id = json.RootElement.GetProperty("gameId").GetString();

            var icon = Path.Combine(RepositoryRoot(), "src", "Synex.Client", "Assets", "Games", $"{id}-icon-64.png");
            Assert.True(File.Exists(icon), $"Missing icon for game '{id}'.");
        }
    }

    [Fact]
    public void Client_project_embeds_the_game_icons()
    {
        var project = XDocument.Load(Path.Combine(RepositoryRoot(), "src", "Synex.Client", "Synex.Client.csproj"));

        Assert.Contains(
            project.Descendants("Resource"),
            resource => resource.Attribute("Include")?.Value == @"Assets\Games\*.png");
    }

    [Theory]
    [InlineData("GamePickerView")]
    [InlineData("ProfileLibraryView")]
    [InlineData("ApplyView")]
    [InlineData("CurrentSettingsView")]
    [InlineData("BackupsView")]
    public void Views_that_name_a_game_show_its_icon(string view)
    {
        var xaml = XDocument.Load(
            Path.Combine(RepositoryRoot(), "src", "Synex.Client", "Views", view + ".xaml"));

        Assert.Contains(xaml.Descendants(), element => element.Name.LocalName == "GameIcon");
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Synex.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Synex.sln not found above the test binaries.");
    }
}

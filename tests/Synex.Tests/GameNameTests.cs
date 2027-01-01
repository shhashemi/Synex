using System.Text.Json;
using System.Text.RegularExpressions;
using Synex.Shared;
using Xunit;

namespace Synex.Tests;

/// <summary>Fails if a Persian spelling of a game name comes back into the app.</summary>
public class GameNameTests
{
    // "counter stra-", "rainbow s-", "six siege" and "CS go/2", with an optional space or zero-width non-joiner.
    private static readonly Regex Transliteration = new(
        "\u06A9\u0627\u0646\u062A\u0631[\u200C ]*\u0627\u0633\u062A\u0631\u0627" +
        "|\u0631[\u06CC\u064A]\u0646[\u200C ]?\u0628\u0648[\u200C ]*\u0633" +
        "|\u0633[\u06CC\u064A]\u06A9\u0633[\u200C ]*\u0633[\u06CC\u064A]\u062C" +
        "|\u0633[\u06CC\u064A][\u200C ]?\u0627\u0633[\u200C ]?(\u06F2|2|\u06AF\u0648)");

    private static readonly string[] Extensions = { ".cs", ".cshtml", ".xaml", ".resx", ".json" };

    [Fact]
    public void App_sources_write_game_names_in_english()
    {
        var root = RepositoryRoot();
        // The app and what it ships with; the website is not covered.
        var files = new[] { "src/Synex.Client", "src/Synex.Core", "src/Synex.Shared", "data" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories))
            .Where(file => Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
            .Where(file => !Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .ToList();

        Assert.NotEmpty(files);
        Assert.Empty(files
            .Where(file => Transliteration.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(root, file)));
    }

    [Theory]
    [InlineData("cs2", "Counter-Strike 2")]
    [InlineData("r6", "Rainbow Six Siege")]
    public void Definitions_use_the_english_name(string gameId, string name)
    {
        var path = Path.Combine(RepositoryRoot(), "data", "definitions", gameId + ".json");
        using var json = JsonDocument.Parse(File.ReadAllText(path));

        Assert.Equal(name, json.RootElement.GetProperty("displayName").GetString());
    }

    [Fact]
    public void In_text_form_isolates_latin_names_only()
    {
        Assert.Equal("\u202ACounter-Strike 2\u202C", GameName.InText("Counter-Strike 2"));
        Assert.Equal("\u0627\u0633\u062A\u06CC\u0645", GameName.InText("\u0627\u0633\u062A\u06CC\u0645"));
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

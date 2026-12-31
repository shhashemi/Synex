using System.Text.RegularExpressions;
using Synex.Shared;
using Xunit;

namespace Synex.Tests;

/// <summary>Fails if the Persian spelling of the brand comes back into shipped text.</summary>
public class BrandNameTests
{
    // Seen/yeh/noon/kaf/seen, with Arabic letter variants, an optional
    // zero-width non-joiner or space between the syllables, plus "sa-inks".
    private static readonly Regex Transliteration = new(
        "\u0633[\u06CC\u064A]\u0646[\u200C ]?\u0650?[\u06A9\u0643]\u0633|\u0633\u0627\u06CC\u0646\u06A9\u0633");

    private static readonly string[] Extensions =
        { ".cs", ".cshtml", ".xaml", ".json", ".js", ".css", ".html", ".ps1", ".xml", ".txt" };

    [Fact]
    public void Shipped_sources_write_the_brand_in_latin_letters()
    {
        var root = RepositoryRoot();
        var files = new[] { "src", "scripts", "data" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories))
            .Where(file => Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
            .Where(file => !IsBuildOutput(Path.GetRelativePath(root, file)))
            .ToList();

        Assert.NotEmpty(files);
        var offenders = files
            .Where(file => Transliteration.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(root, file));
        Assert.Empty(offenders);
    }

    [Fact]
    public void In_text_form_wraps_the_name_in_a_left_to_right_embedding()
    {
        Assert.Equal("\u202ASynex\u202C", Brand.InText);
    }

    private static bool IsBuildOutput(string relativePath) =>
        relativePath.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj");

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

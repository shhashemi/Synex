using Synex.Core.Detection;
using Synex.Core.Profiles;
using Xunit;

namespace Synex.Tests.Detection;

public class SteamLibrariesTests
{
    [Fact]
    public void ParsesCurrentLayoutAndIgnoresAppsBlock()
    {
        const string vdf = """
            "libraryfolders"
            {
                "0"
                {
                    "path"    "C:\\Program Files (x86)\\Steam"
                    "apps"
                    {
                        "730"    "123"
                    }
                }
                "1"
                {
                    "path"    "G:\\SteamLibrary"
                }
            }
            """;

        Assert.Equal(
            [@"C:\Program Files (x86)\Steam", @"G:\SteamLibrary"],
            SteamLibraries.ParseLibraryPaths(vdf));
    }

    [Fact]
    public void ParsesOldLayout()
    {
        const string vdf = """
            "LibraryFolders"
            {
                "TimeNextStatsReport"    "123"
                "1"    "D:\\Games"
            }
            """;

        Assert.Equal([@"D:\Games"], SteamLibraries.ParseLibraryPaths(vdf));
    }

    [Theory]
    [InlineData("Counter-Strike Global Offensive", "Counter-Strike Global Offensive")]
    [InlineData("..", null)]
    [InlineData("a/b", null)]
    public void InstallDirMustBeAPlainFolderName(string value, string? expected)
    {
        var acf = $"\"AppState\"\n{{\n\t\"installdir\"\t\t\"{value}\"\n}}\n";

        Assert.Equal(expected, SteamLibraries.ParseInstallDirName(acf));
    }

    [Fact]
    public void FindsGameInSecondaryLibrary()
    {
        var root = Directory.CreateTempSubdirectory("synex-steam-");

        try
        {
            var steam = Path.Combine(root.FullName, "Steam");
            var library = Path.Combine(root.FullName, "Library");
            var game = Path.Combine(library, "steamapps", "common", "CS2 Folder");
            Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
            Directory.CreateDirectory(game);

            var escaped = library.Replace(@"\", @"\\", StringComparison.Ordinal);
            File.WriteAllText(
                Path.Combine(steam, "steamapps", "libraryfolders.vdf"),
                $"\"libraryfolders\"\n{{\n\"1\"\n{{\n\"path\" \"{escaped}\"\n}}\n}}\n");
            File.WriteAllText(
                Path.Combine(library, "steamapps", "appmanifest_730.acf"),
                "\"AppState\"\n{\n\"installdir\" \"CS2 Folder\"\n}\n");

            var libraries = SteamLibraries.FindLibraries(steam);

            Assert.Equal([game], SteamLibraries.FindInstallFolders(libraries, SteamLibraries.Cs2AppId, "unused"));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void SanitizerRedactsSteamUserDataAccountId()
    {
        Assert.Equal(
            @"C:\Steam\userdata\[REDACTED]\730",
            ProfileSanitizer.Sanitize(@"C:\Steam\userdata\12345678\730"));
    }
}

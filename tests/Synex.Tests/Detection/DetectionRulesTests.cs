using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;
using Xunit;

namespace Synex.Tests.Detection;

public class DetectionRulesTests
{
    [Theory]
    [InlineData("12345678", true)]
    [InlineData("0", false)]
    [InlineData("anonymous", false)]
    [InlineData("-5", false)]
    [InlineData("99999999999", false)]
    public void SteamAccountFolderNames(string name, bool expected)
    {
        Assert.Equal(expected, DetectionRules.IsAccountFolderName(KnownRootKind.SteamUserData, name));
    }

    [Theory]
    [InlineData("0f8fad5b-d9cb-469f-a165-70867728950e", true)]
    [InlineData("0f8fad5bd9cb469fa16570867728950e", false)]
    [InlineData("Benchmark", false)]
    public void UbisoftAccountFolderNames(string name, bool expected)
    {
        Assert.Equal(expected, DetectionRules.IsAccountFolderName(KnownRootKind.UbisoftR6Documents, name));
    }

    [Theory]
    [InlineData("Tom Clancy's Rainbow Six Siege", true)]
    [InlineData("Another Game", false)]
    public void RecognizesR6InstallFolderByName(string folderName, bool expected)
    {
        Assert.Equal(expected, DetectionRules.IsR6InstallFolder(Path.Combine("games", folderName)));
    }

    [Theory]
    [InlineData("steam.exe", "steam")]
    [InlineData("Steam.EXE", "Steam")]
    [InlineData(" upc ", "upc")]
    public void ProcessQueryNameDropsExecutableSuffix(string input, string expected)
    {
        Assert.Equal(expected, DetectionRules.ToProcessQueryName(input));
    }
}

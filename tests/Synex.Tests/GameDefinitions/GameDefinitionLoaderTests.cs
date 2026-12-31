using Synex.Core.GameDefinitions;
using Xunit;

namespace Synex.Tests.GameDefinitions;

public class GameDefinitionLoaderTests
{
    private const string ValidJson = """
    {
      "definitionVersion": 1,
      "gameId": "cs2",
      "displayName": "کانتر استرایک ۲",
      "launchersToClose": [
        { "processName": "steam.exe", "displayName": "استیم" }
      ],
      "accountSource": { "kind": "SteamUserData" },
      "files": [
        {
          "documentKind": "cs2.user_keys",
          "storageType": "KeyValues",
          "allowedRoot": "SteamUserData",
          "relativePath": "730/local/cfg/cs2_user_keys_0.vcfg"
        }
      ]
    }
    """;

    [Fact]
    public void LoadAndValidate_Accepts_A_Well_Formed_Definition()
    {
        var definition = GameDefinitionLoader.LoadAndValidate(ValidJson);

        Assert.Equal("cs2", definition.GameId);
        Assert.Equal(1, definition.DefinitionVersion);
        Assert.Single(definition.Files);
        Assert.Equal(Synex.Shared.GameDefinitions.KnownRootKind.SteamUserData, definition.AccountSource.Kind);
        Assert.Equal(Synex.Shared.GameDefinitions.SettingsStorageType.KeyValues, definition.Files[0].StorageType);
    }

    [Fact]
    public void LoadAndValidate_Throws_On_Malformed_Json()
    {
        var ex = Assert.Throws<GameDefinitionValidationException>(() => GameDefinitionLoader.LoadAndValidate("{ not json"));

        Assert.Contains(ex.Errors, e => e.Contains("Invalid JSON"));
    }

    [Theory]
    [InlineData("\"CS2\"")]       // uppercase not allowed
    [InlineData("\"2cs\"")]       // must start with a letter
    [InlineData("\"cs 2\"")]      // no spaces
    [InlineData("\"\"")]          // empty
    public void Validate_Rejects_Bad_GameId(string gameIdJsonLiteral)
    {
        var json = ValidJson.Replace("\"cs2\"", gameIdJsonLiteral);

        var ex = Assert.Throws<GameDefinitionValidationException>(() => GameDefinitionLoader.LoadAndValidate(json));

        Assert.Contains(ex.Errors, e => e.Contains("GameId"));
    }

    [Fact]
    public void Validate_Rejects_File_DocumentKind_Not_Prefixed_By_GameId()
    {
        var json = ValidJson.Replace("\"cs2.user_keys\"", "\"r6.wrong_prefix\"");

        var ex = Assert.Throws<GameDefinitionValidationException>(() => GameDefinitionLoader.LoadAndValidate(json));

        Assert.Contains(ex.Errors, e => e.Contains("must start with"));
    }

    [Fact]
    public void Validate_Rejects_Duplicate_DocumentKinds()
    {
        var json = ValidJson.Replace(
            "\"files\": [",
            """
            "files": [
              {
                "documentKind": "cs2.user_keys",
                "storageType": "KeyValues",
                "allowedRoot": "SteamUserData",
                "relativePath": "730/local/cfg/cs2_user_keys_1.vcfg"
              },
            """);

        var ex = Assert.Throws<GameDefinitionValidationException>(() => GameDefinitionLoader.LoadAndValidate(json));

        Assert.Contains(ex.Errors, e => e.Contains("Duplicate file DocumentKind"));
    }

    [Fact]
    public void Validate_Requires_At_Least_One_File()
    {
        const string json = """
        {
          "definitionVersion": 1,
          "gameId": "cs2",
          "displayName": "کانتر استرایک ۲",
          "launchersToClose": [],
          "accountSource": { "kind": "SteamUserData" },
          "files": []
        }
        """;

        var ex = Assert.Throws<GameDefinitionValidationException>(() => GameDefinitionLoader.LoadAndValidate(json));

        Assert.Contains(ex.Errors, e => e.Contains("at least one file"));
    }

    [Theory]
    [InlineData("../../etc/passwd", false)]
    [InlineData("/etc/passwd", false)]
    [InlineData("C:/Windows/system32", false)]
    [InlineData(@"730\local\cfg\cs2_video.txt", false)]
    [InlineData("730/local/cfg/../../../secrets.txt", false)]
    [InlineData("730//local/cfg", false)]
    [InlineData("730/local/cfg/", false)]
    [InlineData("", false)]
    [InlineData("730/local/cfg/cs2_video.txt", true)]
    public void IsSafeRelativePath_Enforces_The_Allowed_Root_Safety_Check(string path, bool expectedSafe)
    {
        var isSafe = GameDefinitionLoader.IsSafeRelativePath(path, out var error);

        Assert.Equal(expectedSafe, isSafe);

        if (!expectedSafe)
        {
            Assert.NotNull(error);
        }
    }

    [Fact]
    public void Validate_Rejects_Unsafe_RelativePath_On_A_File()
    {
        var json = ValidJson.Replace(
            "\"730/local/cfg/cs2_user_keys_0.vcfg\"",
            "\"../../../etc/passwd\"");

        var ex = Assert.Throws<GameDefinitionValidationException>(() => GameDefinitionLoader.LoadAndValidate(json));

        Assert.Contains(ex.Errors, e => e.Contains("unsafe RelativePath"));
    }
}

using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Xunit;

namespace Synex.Tests.Profiles;

public class ProfileStorageTests
{
    private static readonly DocumentKind VideoKind = new("cs2.video");
    private static readonly DocumentKind KeysKind = new("cs2.user_keys");

    private static readonly DateTimeOffset CreatedAt = new(2026, 1, 1, 12, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset UpdatedAt = new(2026, 1, 2, 8, 15, 0, TimeSpan.Zero);

    private static GameProfile SampleProfile() => GameProfile.Restore(
        "p1", "cs2", "My Profile", CreatedAt, UpdatedAt,
        [
            new ProfileDocument(VideoKind, "resolution_width=1920\nresolution_height=1080\n"),
            new ProfileDocument(KeysKind, "\"attack\"    \"mouse1\"\n"),
        ]);

    [Fact]
    public void Serialize_Then_Deserialize_Round_Trips_All_Fields()
    {
        var profile = SampleProfile();

        var json = ProfileStorage.Serialize(profile);
        var restored = ProfileStorage.Deserialize(json);

        Assert.Equal(profile.Id, restored.Id);
        Assert.Equal(profile.GameId, restored.GameId);
        Assert.Equal(profile.Name, restored.Name);
        Assert.Equal(profile.CreatedAtUtc, restored.CreatedAtUtc);
        Assert.Equal(profile.UpdatedAtUtc, restored.UpdatedAtUtc);
        Assert.Equal(2, restored.Documents.Length);
        Assert.Equal("resolution_width=1920\nresolution_height=1080\n", restored.GetDocumentOrDefault(VideoKind)?.RawText);
        Assert.Equal("\"attack\"    \"mouse1\"\n", restored.GetDocumentOrDefault(KeysKind)?.RawText);
    }

    [Fact]
    public void Serialize_Includes_The_Current_Format_Version()
    {
        var json = ProfileStorage.Serialize(SampleProfile());

        Assert.Contains($"\"FormatVersion\": {ProfileStorage.CurrentFormatVersion}", json);
    }

    [Fact]
    public void Deserialize_Throws_On_Malformed_Json()
    {
        Assert.Throws<System.Text.Json.JsonException>(() => ProfileStorage.Deserialize("{ not json"));
    }

    [Fact]
    public void Deserialize_Throws_When_A_Required_Field_Is_Missing()
    {
        const string json = """
        {
          "FormatVersion": 1,
          "GameId": "cs2",
          "Name": "My Profile",
          "CreatedAtUtc": "2026-01-01T12:30:00+00:00",
          "UpdatedAtUtc": "2026-01-02T08:15:00+00:00",
          "Documents": []
        }
        """;

        // "Id" is missing.
        Assert.Throws<System.Text.Json.JsonException>(() => ProfileStorage.Deserialize(json));
    }

    [Fact]
    public void SaveToFile_Then_LoadFromFile_Round_Trips_Through_A_File_System()
    {
        var fileSystem = new InMemoryFileSystem();
        var profile = SampleProfile();

        ProfileStorage.SaveToFile(profile, fileSystem, "/profiles/p1.json");

        Assert.True(fileSystem.FileExists("/profiles/p1.json"));

        var loaded = ProfileStorage.LoadFromFile(fileSystem, "/profiles/p1.json");

        Assert.Equal(profile.Id, loaded.Id);
        Assert.Equal(profile.Name, loaded.Name);
        Assert.Equal(2, loaded.Documents.Length);
    }

    [Fact]
    public void SaveToFile_Overwrites_An_Existing_File()
    {
        var fileSystem = new InMemoryFileSystem();
        fileSystem.Seed("/profiles/p1.json", "stale content");

        ProfileStorage.SaveToFile(SampleProfile(), fileSystem, "/profiles/p1.json");

        var loaded = ProfileStorage.LoadFromFile(fileSystem, "/profiles/p1.json");
        Assert.Equal("My Profile", loaded.Name);
    }
}

using Synex.Core.Profiles;
using Synex.Core.Settings;
using Xunit;

namespace Synex.Tests.Profiles;

public class GameProfileTests
{
    private static readonly DocumentKind VideoKind = new("cs2.video");
    private static readonly DocumentKind KeysKind = new("cs2.user_keys");

    private static readonly DateTimeOffset CreatedAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset UpdatedAt = new(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_Stamps_Both_Timestamps_The_Same()
    {
        var profile = GameProfile.Create("p1", "cs2", "My Profile", CreatedAt, [new ProfileDocument(VideoKind, "video text")]);

        Assert.Equal(CreatedAt, profile.CreatedAtUtc);
        Assert.Equal(CreatedAt, profile.UpdatedAtUtc);
        Assert.Equal("p1", profile.Id);
        Assert.Equal("cs2", profile.GameId);
        Assert.Equal("My Profile", profile.Name);
    }

    [Fact]
    public void Restore_Tracks_Created_And_Updated_Independently()
    {
        var profile = GameProfile.Restore("p1", "cs2", "My Profile", CreatedAt, UpdatedAt, []);

        Assert.Equal(CreatedAt, profile.CreatedAtUtc);
        Assert.Equal(UpdatedAt, profile.UpdatedAtUtc);
    }

    [Fact]
    public void WithName_Returns_A_New_Instance_And_Updates_Timestamp()
    {
        var original = GameProfile.Create("p1", "cs2", "Old Name", CreatedAt, []);

        var renamed = original.WithName("New Name", UpdatedAt);

        Assert.Equal("Old Name", original.Name);
        Assert.Equal("New Name", renamed.Name);
        Assert.Equal(CreatedAt, renamed.CreatedAtUtc);
        Assert.Equal(UpdatedAt, renamed.UpdatedAtUtc);
    }

    [Fact]
    public void WithDocuments_Replaces_Documents_And_Updates_Timestamp()
    {
        var original = GameProfile.Create("p1", "cs2", "Name", CreatedAt, [new ProfileDocument(VideoKind, "old")]);

        var updated = original.WithDocuments([new ProfileDocument(VideoKind, "new"), new ProfileDocument(KeysKind, "keys")], UpdatedAt);

        Assert.Single(original.Documents);
        Assert.Equal("old", original.GetDocumentOrDefault(VideoKind)?.RawText);

        Assert.Equal(2, updated.Documents.Length);
        Assert.Equal("new", updated.GetDocumentOrDefault(VideoKind)?.RawText);
        Assert.Equal("keys", updated.GetDocumentOrDefault(KeysKind)?.RawText);
        Assert.Equal(UpdatedAt, updated.UpdatedAtUtc);
    }

    [Fact]
    public void GetDocumentOrDefault_Returns_Null_For_Missing_Kind()
    {
        var profile = GameProfile.Create("p1", "cs2", "Name", CreatedAt, []);

        Assert.Null(profile.GetDocumentOrDefault(VideoKind));
    }

    [Theory]
    [InlineData("", "cs2", "name")]
    [InlineData("p1", "", "name")]
    [InlineData("p1", "cs2", "")]
    [InlineData("p1", "cs2", "   ")]
    public void Create_Rejects_Empty_Fields(string id, string gameId, string name)
    {
        Assert.Throws<ArgumentException>(() => GameProfile.Create(id, gameId, name, CreatedAt, []));
    }

    [Fact]
    public void Create_Rejects_Duplicate_Document_Kinds()
    {
        Assert.Throws<ArgumentException>(() => GameProfile.Create(
            "p1", "cs2", "Name", CreatedAt,
            [new ProfileDocument(VideoKind, "a"), new ProfileDocument(VideoKind, "b")]));
    }
}

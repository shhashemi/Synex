using Synex.Core.Profiles;
using Synex.Core.Settings;
using Xunit;

namespace Synex.Tests.Profiles;

public class ProfileSanitizerTests
{
    [Fact]
    public void Sanitize_Redacts_SteamId64()
    {
        const string text = "userdata path for 76561198012345678 found";

        var result = ProfileSanitizer.Sanitize(text);

        Assert.DoesNotContain("76561198012345678", result);
        Assert.Contains("[REDACTED]", result);
    }

    [Fact]
    public void Sanitize_Redacts_Guid_Shaped_Ubisoft_Id()
    {
        const string text = "ubisoft account: 3f2504e0-4f89-11d3-9a0c-0305e82c3301 end";

        var result = ProfileSanitizer.Sanitize(text);

        Assert.DoesNotContain("3f2504e0-4f89-11d3-9a0c-0305e82c3301", result);
        Assert.Contains("[REDACTED]", result);
    }

    [Fact]
    public void Sanitize_Redacts_Windows_User_Path_Username_Only()
    {
        const string text = @"path=C:\Users\JohnDoe\Documents\My Games\Rainbow Six - Siege";

        var result = ProfileSanitizer.Sanitize(text);

        Assert.DoesNotContain("JohnDoe", result);
        Assert.Contains(@"C:\Users\[REDACTED]\Documents\My Games\Rainbow Six - Siege", result);
    }

    [Fact]
    public void Sanitize_Redacts_Unix_Home_Path_Username_Only()
    {
        const string text = "path=/home/johndoe/.config/synex";

        var result = ProfileSanitizer.Sanitize(text);

        Assert.DoesNotContain("johndoe", result);
        Assert.Contains("/home/[REDACTED]/.config/synex", result);
    }

    [Fact]
    public void Sanitize_Redacts_Known_Identifiers_Even_Without_A_Recognized_Shape()
    {
        const string text = "display_name=xXProGamerXx";

        var result = ProfileSanitizer.Sanitize(text, ["xXProGamerXx"]);

        Assert.DoesNotContain("xXProGamerXx", result);
        Assert.Contains("[REDACTED]", result);
    }

    [Fact]
    public void Sanitize_Leaves_Ordinary_Settings_Text_Unchanged()
    {
        const string text = "fps_max=240\nresolution_width=1920\n";

        var result = ProfileSanitizer.Sanitize(text);

        Assert.Equal(text, result);
    }

    [Fact]
    public void RedactKnownIdentifiers_Prefers_Longest_Match_So_No_Partial_Fragment_Remains()
    {
        const string text = "account=JohnDoeExtra";

        var result = ProfileSanitizer.RedactKnownIdentifiers(text, ["JohnDoe", "JohnDoeExtra"]);

        Assert.Equal("account=[REDACTED]", result);
    }

    [Fact]
    public void SanitizeProfile_Sanitizes_Every_Document_And_Returns_A_New_Profile()
    {
        var kind = new DocumentKind("r6.game_settings");
        var createdAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var updatedAt = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);

        var profile = GameProfile.Create(
            "p1", "r6", "My Profile", createdAt,
            [new ProfileDocument(kind, @"path=C:\Users\JohnDoe\Documents")]);

        var sanitized = ProfileSanitizer.SanitizeProfile(profile, updatedAt);

        // The original profile is untouched (immutable "with"-style update).
        Assert.Contains("JohnDoe", profile.GetDocumentOrDefault(kind)?.RawText);
        Assert.Equal(createdAt, profile.UpdatedAtUtc);

        Assert.DoesNotContain("JohnDoe", sanitized.GetDocumentOrDefault(kind)?.RawText);
        Assert.Contains(@"C:\Users\[REDACTED]\Documents", sanitized.GetDocumentOrDefault(kind)?.RawText ?? string.Empty);
        Assert.Equal(updatedAt, sanitized.UpdatedAtUtc);
    }
}

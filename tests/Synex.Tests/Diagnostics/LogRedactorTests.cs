using Synex.Core.Diagnostics;
using Xunit;

namespace Synex.Tests.Diagnostics;

public class LogRedactorTests
{
    private const string Profile = @"C:\Users\Sara";

    [Theory]
    [InlineData(@"Cannot open 'C:\Users\Sara\AppData\x.json'.", @"Cannot open '%USERPROFILE%\AppData\x.json'.")]
    [InlineData("c:/users/sara/file", "%USERPROFILE%/file")]
    [InlineData(@"Folder C:\Users\Sara", "Folder %USERPROFILE%")]
    public void Redact_HidesTheProfileFolder(string text, string expected) =>
        Assert.Equal(expected, LogRedactor.Redact(text, Profile));

    [Fact]
    public void Redact_LeavesOtherUsersWithTheSamePrefix() =>
        Assert.Equal(@"C:\Users\Sarah\a", LogRedactor.Redact(@"C:\Users\Sarah\a", Profile));

    [Theory]
    [InlineData(@"D:\Steam\userdata\123456\730", @"D:\Steam\userdata\<id>\730")]
    [InlineData("Steam/userdata/42/config", "Steam/userdata/<id>/config")]
    [InlineData(@"R6\0a1b2c3d-1111-2222-3333-444455556666\GameSettings.ini", @"R6\<id>\GameSettings.ini")]
    public void Redact_HidesAccountFolders(string text, string expected) =>
        Assert.Equal(expected, LogRedactor.Redact(text, null));
}

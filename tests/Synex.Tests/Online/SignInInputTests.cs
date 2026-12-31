using Synex.Core.Online;
using Xunit;

namespace Synex.Tests.Online;

public sealed class SignInInputTests
{
    [Theory]
    [InlineData("123456", "123456")]
    [InlineData("۱۲۳۴۵۶", "123456")]
    [InlineData("١٢٣ ٤٥٦", "123456")]
    [InlineData("\u200F123456 ", "123456")]
    [InlineData("12345", null)]
    [InlineData("12345a", null)]
    [InlineData(null, null)]
    public void NormalizeCode_AcceptsSixDigitsInAnyScript(string? typed, string? expected) =>
        Assert.Equal(expected, SignInInput.NormalizeCode(typed));

    [Theory]
    [InlineData(" user@example.com\u200F", "user@example.com")]
    [InlineData("user", null)]
    [InlineData("@example.com", null)]
    [InlineData("us er@example.com", null)]
    public void NormalizeEmail_TrimsOrRejects(string typed, string? expected) =>
        Assert.Equal(expected, SignInInput.NormalizeEmail(typed));
}

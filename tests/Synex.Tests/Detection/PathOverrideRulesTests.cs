using Synex.Core.Detection;
using Xunit;

namespace Synex.Tests.Detection;

public sealed class PathOverrideRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void TryNormalize_Blank_MeansAutomatic(string? input)
    {
        Assert.True(PathOverrideRules.TryNormalize(input, out var path));
        Assert.Null(path);
    }

    [Theory]
    [InlineData("relative/folder")]
    [InlineData("/no/such/folder/synex")]
    public void TryNormalize_RejectsRelativeAndMissingFolders(string input) =>
        Assert.False(PathOverrideRules.TryNormalize(input, out _));

    [Fact]
    public void TryNormalize_AcceptsQuotedExistingFolder()
    {
        var folder = Path.TrimEndingDirectorySeparator(Path.GetTempPath());

        Assert.True(PathOverrideRules.TryNormalize($"\"{folder}{Path.DirectorySeparatorChar}\"", out var path));
        Assert.Equal(folder, path);
    }
}

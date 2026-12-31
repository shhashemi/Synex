using System.Xml.Linq;
using Xunit;

namespace Synex.Tests;

/// <summary>Smooth scrolling reaches every view through these shared styles.</summary>
public class SmoothScrollStyleTests
{
    [Theory]
    [InlineData("{x:Type ScrollViewer}", "motion:SmoothScroll.IsEnabled", "True")]
    [InlineData("{x:Type ListBox}", "VirtualizingPanel.ScrollUnit", "Pixel")]
    public void Implicit_style_turns_it_on(string targetType, string property, string value)
    {
        var controls = XDocument.Load(Path.Combine(RepositoryRoot(), "src", "Synex.Client", "Themes", "Controls.xaml"));
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";

        var style = controls.Root!.Elements()
            .Single(element => element.Name.LocalName == "Style"
                && element.Attribute(x + "Key") is null
                && element.Attribute("TargetType")?.Value == targetType);

        Assert.Contains(
            style.Elements(),
            setter => setter.Attribute("Property")?.Value == property && setter.Attribute("Value")?.Value == value);
    }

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

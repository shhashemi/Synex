using System.Xml.Linq;
using Xunit;

namespace Synex.Tests;

/// <summary>
/// The native title bar mirrors (caption buttons move to the left) when a WPF
/// Window itself is right-to-left, so windows stay LTR and their content is RTL.
/// XAML is read as text because WPF cannot run on the Linux test job.
/// </summary>
public class WindowFlowDirectionTests
{
    [Fact]
    public void Windows_keep_ltr_chrome_and_rtl_content()
    {
        var client = Path.Combine(RepositoryRoot(), "src", "Synex.Client");
        var windows = Directory.EnumerateFiles(client, "*.xaml", SearchOption.AllDirectories)
            .Select(file => XDocument.Load(file).Root!)
            .Where(root => root.Name.LocalName == "Window")
            .ToList();

        Assert.NotEmpty(windows);
        foreach (var window in windows)
        {
            Assert.Null(window.Attribute("FlowDirection"));

            // Elements with a dot in their name are property elements (Window.Resources).
            var content = window.Elements().Single(element => !element.Name.LocalName.Contains('.'));
            Assert.Equal("RightToLeft", content.Attribute("FlowDirection")?.Value);
        }
    }

    [Fact]
    public void Shared_window_style_does_not_mirror_the_window()
    {
        var app = XDocument.Load(Path.Combine(RepositoryRoot(), "src", "Synex.Client", "App.xaml"));

        Assert.DoesNotContain(
            app.Descendants().Where(element => element.Name.LocalName == "Setter"),
            setter => setter.Attribute("Property")?.Value == "FlowDirection");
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

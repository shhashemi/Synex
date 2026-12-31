using System.Text.RegularExpressions;
using Xunit;

namespace Synex.Tests;

/// <summary>Fails if Free/Pro plan UI or limits come back into the client.</summary>
public class NoPlanUiTests
{
    private static readonly Regex PlanUi = new(
        "PlanService|AccountSlots|ShowUpgrade|Upgrade(Command|Text|Hint)|PlanText|\"Plan\\.|Picker\\.AccountLimit");

    private static readonly Regex PlanText = new("پلن|plan--pro|plans-title|\\bPro\\b");

    [Fact]
    public void Client_sources_have_no_plan_ui_or_limits()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Synex.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var client = Path.Combine(directory.FullName, "src", "Synex.Client");
        var files = Directory.EnumerateFiles(client, "*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".cs" or ".xaml")
            .Where(file => !Path.GetRelativePath(client, file)
                .Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .ToList();

        Assert.NotEmpty(files);
        Assert.Empty(files.Where(file => PlanUi.IsMatch(File.ReadAllText(file))));
    }

    [Fact]
    public void Website_pages_have_no_plan_text()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Synex.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var pages = Path.Combine(directory.FullName, "src", "Synex.Server", "Pages");
        var files = Directory.EnumerateFiles(pages, "*.cshtml", SearchOption.AllDirectories).ToList();

        Assert.NotEmpty(files);
        Assert.Empty(files.Where(file => PlanText.IsMatch(File.ReadAllText(file))));
    }
}

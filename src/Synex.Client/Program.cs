using Velopack;

namespace Synex.Client;

/// <summary>The real entry point (see StartupObject in the project file).</summary>
public static class Program
{
    [STAThread]
    public static void Main()
    {
        // Must run first: Velopack starts the app with special arguments during
        // install, update and uninstall, and may exit or restart it here.
        VelopackApp.Build().Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Extensions.Logging;
using Synex.Client.Motion;
using Synex.Client.ViewModels;

namespace Synex.Client;

/// <summary>The navigation shell: side list, header with today's Jalali date and the current page.</summary>
public partial class MainWindow : Window
{
    public MainWindow(ShellViewModel shell, IMotionService motion, ILogger<MainWindow> logger)
    {
        MotionBehaviors.Use(motion);
        InitializeComponent();

        DataContext = shell;

        SourceInitialized += (_, _) => UseDarkTitleBar();

        // The window lives as long as the app.
        Activated += (_, _) => shell.RefreshToday();

        Loaded += (_, _) =>
        {
            logger.LogInformation(
                "Main window loaded at {Left},{Top}, size {Width}x{Height}.", Left, Top, ActualWidth, ActualHeight);
            this.EnsureOpaqueAfter(TimeSpan.FromSeconds(1));
            shell.Ad.Start();
            UpdateCard.ApplyCardShadow(motion);
        };
        ContentRendered += (_, _) => logger.LogInformation("Main window content rendered.");
        IsVisibleChanged += (_, e) => logger.LogInformation("Main window visible: {Visible}.", e.NewValue);
        Closing += (_, _) => logger.LogInformation("Main window closing.");
        Closed += (_, _) => logger.LogInformation("Main window closed.");

        logger.LogInformation("Main window created.");
    }

    // Native title bar in dark colours; the caption buttons stay where Windows puts
    // them. Older builds of Windows 10 return an error, which is safe to ignore.
    private void UseDarkTitleBar()
    {
        const int DwmwaUseImmersiveDarkMode = 20;
        var enabled = 1;
        _ = DwmSetWindowAttribute(
            new WindowInteropHelper(this).Handle, DwmwaUseImmersiveDarkMode, ref enabled, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}

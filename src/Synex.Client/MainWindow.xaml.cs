using System.Windows;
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
}

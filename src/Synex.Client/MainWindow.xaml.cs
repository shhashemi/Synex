using System.ComponentModel;
using System.Windows;
using Microsoft.Extensions.Logging;
using Synex.Client.Motion;
using Synex.Client.Navigation;
using Synex.Client.ViewModels;

namespace Synex.Client;

/// <summary>The navigation shell: side list, header with today's Jalali date and the current page.</summary>
public partial class MainWindow : Window
{
    private readonly IMotionService _motion;

    public MainWindow(ShellViewModel shell, IMotionService motion, ILogger<MainWindow> logger)
    {
        InitializeComponent();

        _motion = motion;
        DataContext = shell;

        // Both the window and the navigation service live as long as the app.
        shell.Navigation.PropertyChanged += OnNavigationChanged;
        Activated += (_, _) => shell.RefreshToday();

        logger.LogInformation("Main window created.");
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(INavigationService.CurrentPage))
        {
            PageHost.FadeIn(_motion);
        }
    }
}

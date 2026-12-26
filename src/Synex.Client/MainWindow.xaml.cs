using System.Windows;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;

namespace Synex.Client;

/// <summary>
/// Placeholder shell window. Replaced by the real navigation shell in D4;
/// for now it only proves the window is resolved through DI, logs and
/// localization work.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(ILocalizationService localization, ILogger<MainWindow> logger)
    {
        InitializeComponent();

        Title = localization.GetString("AppTitle");
        TitleText.Text = localization.GetString("AppTitle");

        logger.LogInformation("Main window created.");
    }
}

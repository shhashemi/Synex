using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Motion;
using Synex.Client.Services;
using Synex.Client.Themes;

namespace Synex.Client;

/// <summary>
/// Application entry point: builds the DI container, applies the Persian UI
/// culture and red theme, loads the Light-appearance choice, and shows the
/// main window. The real navigation shell is added in D4; this wiring
/// stays stable under it.
/// </summary>
public partial class App : Application
{
    private IServiceProvider? _services;

    /// <summary>The app's DI container, available once <see cref="OnStartup"/> has run.</summary>
    public IServiceProvider Services => _services
        ?? throw new InvalidOperationException($"{nameof(Services)} is only available after startup.");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection().AddSynexClient();
        _services = services.BuildServiceProvider();

        var localization = _services.GetRequiredService<ILocalizationService>();
        ApplyCulture(localization.CurrentCulture);

        // Overrides Themes/Typography.xaml's placeholder "AppFontFamily"
        // entry with the bundled Persian font, or keeps the same
        // Windows-font fallback if that asset hasn't been added yet (see
        // docs/ASSETS.md). DynamicResource consumers throughout the theme
        // pick this up automatically.
        Resources["AppFontFamily"] = FontLoader.ResolveAppFontFamily();

        // Blocking: this only reads a small local JSON file (or finds none
        // and keeps defaults), and must finish before any window shows so
        // the very first frame already respects Light appearance.
        var motion = _services.GetRequiredService<IMotionService>();
        motion.InitializeAsync().GetAwaiter().GetResult();

        var logger = _services.GetRequiredService<ILogger<App>>();
        logger.LogInformation(
            "Synex starting up (culture {Culture}, light appearance {LightAppearance}).",
            localization.CurrentCulture.Name,
            motion.LightAppearanceEnabled);

        var mainWindow = _services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void ApplyCulture(CultureInfo culture)
    {
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        // New windows/controls pick up the right-to-left flow and the
        // matching culture for number/date formatting from this; see the
        // Window style in App.xaml for FlowDirection itself.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
    }
}

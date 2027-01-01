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
using Synex.Client.ViewModels;
using Synex.Core.Online;
using Synex.Core.Updates;

namespace Synex.Client;

/// <summary>
/// Application entry point: builds the DI container, applies the Persian UI
/// culture and red theme, loads the Light-appearance choice, and shows the
/// main window. The window itself is the navigation shell.
/// </summary>
public partial class App : Application
{
    private IServiceProvider? _services;
    private ILogger? _logger;

    /// <summary>The app's DI container, available once <see cref="OnStartup"/> has run.</summary>
    public IServiceProvider Services => _services
        ?? throw new InvalidOperationException($"{nameof(Services)} is only available after startup.");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Logging and error handlers come first, so any later failure is visible.
        var fileLogger = new FileLoggerProvider();
        var logger = fileLogger.CreateLogger(typeof(App).FullName!);
        _logger = logger;
        Console.WriteLine($"Synex log file: {fileLogger.FilePath}");

        var crashReporter = new CrashReporter(this, logger, fileLogger.FilePath);
        crashReporter.Attach();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => logger.LogInformation("Process exit.");

        try
        {
            Start(fileLogger, logger);
        }
        catch (Exception ex)
        {
            crashReporter.Fail(ex, "startup");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.LogInformation("Application exit with code {ExitCode}.", e.ApplicationExitCode);

        // A downloaded update is installed once the process has ended.
        _services?.GetService<AutoUpdater>()?.OnExit();
        base.OnExit(e);
    }

    private void Start(FileLoggerProvider fileLogger, ILogger logger)
    {
        var services = new ServiceCollection().AddSynexClient(fileLogger);
        _services = services.BuildServiceProvider();

        var localization = _services.GetRequiredService<ILocalizationService>();
        ApplyCulture(localization.CurrentCulture);

        // Overrides Themes/Typography.xaml's placeholder "AppFontFamily"
        // entry with the bundled Persian font, or keeps the same
        // Windows-font fallback if that asset hasn't been added yet (see
        // docs/ASSETS.md). DynamicResource consumers throughout the theme
        // pick this up automatically.
        Resources["AppFontFamily"] = FontLoader.ResolveAppFontFamily();

        // Blocking: must finish before any window shows. Run on the thread
        // pool, because awaiting on the blocked UI thread would deadlock as
        // soon as the settings file exists.
        var motion = _services.GetRequiredService<IMotionService>();
        Task.Run(() => motion.InitializeAsync()).GetAwaiter().GetResult();
        AppearanceResources.Attach(this, motion);

        var store = _services.GetRequiredService<IUserSettingsStore>();
        var settings = Task.Run(() => store.LoadAsync()).GetAwaiter().GetResult();
        _services.GetRequiredService<PathOverrides>()
            .Set(settings.SteamPathOverride, settings.R6DocumentsOverride);

        logger.LogInformation(
            "Synex starting up (culture {Culture}, light appearance {LightAppearance}).",
            localization.CurrentCulture.Name,
            motion.LightAppearanceEnabled);

        var mainWindow = _services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        WindowPlacement.FitToWorkingArea(mainWindow);
        mainWindow.Show();
        mainWindow.Activate();

        // In the background: startup never waits for the server.
        _ = Task.Run(() => UpdateDefinitionsAsync(logger));
        _ = _services.GetRequiredService<UpdateViewModel>().StartAsync();
    }

    private async Task UpdateDefinitionsAsync(ILogger logger)
    {
        try
        {
            var count = await Services.GetRequiredService<BuiltInDefinitions>()
                .UpdateAsync(Services.GetRequiredService<SynexApiClient>());
            logger.LogInformation("Downloaded {Count} game definition update(s).", count);
        }
        catch (Exception ex)
        {
            // Only the type: messages may contain local paths.
            logger.LogWarning("Definition update failed: {Error}.", ex.GetType().Name);
        }
    }

    private static void ApplyCulture(CultureInfo culture)
    {
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        // New windows/controls pick up the matching culture for number/date
        // formatting from this. Right-to-left flow is set on each window's
        // content root (see the Window style in App.xaml).
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
    }
}

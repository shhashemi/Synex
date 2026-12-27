using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Synex.Client.Detection;
using Synex.Client.Localization;
using Synex.Client.Motion;
using Synex.Client.Navigation;
using Synex.Client.ViewModels;
using Synex.Core.Detection;
using Synex.Core.Formatting;

namespace Synex.Client.Services;

/// <summary>Composition root: registers everything the client resolves through DI.</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSynexClient(this IServiceCollection services, FileLoggerProvider fileLogger)
    {
        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddProvider(fileLogger);
        });

        services.AddSingleton<ILocalizationService, PersianLocalizationService>();
        services.AddSingleton<IUserSettingsStore, JsonUserSettingsStore>();
        services.AddSingleton<IMotionService, MotionService>();

        services.AddSingleton<IJalaliDateService, JalaliDateService>();
        services.AddSingleton<INavigationService, NavigationService>();

        services.AddSingleton<ISteamLocator, SteamLocator>();
        services.AddSingleton<IAccountDiscovery, AccountDiscovery>();
        services.AddSingleton<IGameInstallLocator, GameInstallLocator>();
        services.AddSingleton<GameScanner>();
        services.AddSingleton<BuiltInDefinitions>();
        services.AddSingleton<SelectionContext>();

        // Pages are singletons so their state survives switching screens.
        services.AddSingleton<HomePageViewModel>();
        services.AddSingleton<CurrentSettingsPageViewModel>();
        services.AddSingleton<SettingsPageViewModel>();
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<MainWindow>();

        return services;
    }
}

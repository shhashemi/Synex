using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Motion;

namespace Synex.Client.Services;

/// <summary>Composition root: registers everything the client resolves through DI.</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSynexClient(this IServiceCollection services)
    {
        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddProvider(new FileLoggerProvider());
        });

        services.AddSingleton<ILocalizationService, PersianLocalizationService>();
        services.AddSingleton<IUserSettingsStore, JsonUserSettingsStore>();
        services.AddSingleton<IMotionService, MotionService>();

        services.AddSingleton<MainWindow>();

        return services;
    }
}

using System.IO;
using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Synex.Client.Detection;
using Synex.Client.Localization;
using Synex.Client.Motion;
using Synex.Client.Navigation;
using Synex.Client.ViewModels;
using Synex.Core.Accounts;
using Synex.Core.Detection;
using Synex.Core.Formatting;
using Synex.Core.GameDefinitions;
using Synex.Core.Online;
using Synex.Core.Profiles;
using Synex.Core.Settings.Apply;
using Synex.Core.Updates;
using Synex.Shared.Updates;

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

        services.AddSingleton<PathOverrides>();
        services.AddSingleton<ISteamLocator, SteamLocator>();
        services.AddSingleton<IAccountDiscovery, AccountDiscovery>();
        services.AddSingleton<IGameInstallLocator, GameInstallLocator>();
        services.AddSingleton<GameScanner>();
        services.AddSingleton<SteamAccountNames>();
        services.AddSingleton(new AccountNicknames(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Synex", "accounts")));
        services.AddSingleton(new AccountNameCache(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Synex", "accounts"),
            TimeProvider.System));
        services.AddSingleton(provider => new SteamProfileNames(
            new HttpClient(),
            provider.GetRequiredService<AccountNameCache>(),
            // A blocking read of a small local file, always off the UI thread (see
            // HomePageViewModel.FillOnlineNamesAsync): cheap enough not to cache separately,
            // and it must see a consent withdrawn mid-session, not one read at startup.
            () => provider.GetRequiredService<IUserSettingsStore>()
                .LoadAsync().GetAwaiter().GetResult().AccountLookupAllowed,
            TimeProvider.System));
        services.AddSingleton(provider => new DefinitionUpdater(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Synex", "definitions"),
            provider.GetRequiredService<IFileSystem>(),
            BuiltInDefinitions.LoadPublicKey()));
        services.AddSingleton<BuiltInDefinitions>();
        services.AddSingleton<IRunningProcessChecker, RunningProcessChecker>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ApplyFlow>();
        services.AddSingleton<ApplyRunViewModel>();
        services.AddSingleton(provider => new BackupLibrary(
            AppPaths.Backups,
            provider.GetRequiredService<IFileSystem>(),
            provider.GetRequiredService<IRunningProcessChecker>(),
            provider.GetRequiredService<IAccountDiscovery>(),
            provider.GetRequiredService<IClock>()));
        services.AddSingleton<SelectionContext>();

        services.AddSingleton<IFileSystem, PhysicalFileSystem>();
        services.AddSingleton(provider => new ProfileRepository(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Synex", "profiles"),
            provider.GetRequiredService<IFileSystem>()));
        services.AddSingleton<IProfileNameDialog, ProfileNameDialog>();

        services.AddSingleton<IConfirmDialog, ConfirmDialog>();

        services.AddSingleton<ApplySession>();

        // Online features. No redirects: a token must never follow one elsewhere.
        services.AddSingleton<ITokenStore, DpapiTokenStore>();
        services.AddSingleton(_ => ServerAddress.Resolve(BuildSettings.ServerUrl));
        services.AddSingleton(provider => new MinimumVersionHandler(
            new Uri(provider.GetRequiredService<Uri>(), UpdateRoutes.VersionPolicy.TrimStart('/')),
            UpdateViewModel.CurrentVersion,
            TimeProvider.System)
        {
            InnerHandler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            },
        });
        services.AddSingleton<ActivityTracker>();
        services.AddSingleton<VelopackUpdateClient>();
        services.AddSingleton(provider =>
        {
            var logger = provider.GetRequiredService<ILogger<AutoUpdater>>();
            return new AutoUpdater(
                provider.GetRequiredService<VelopackUpdateClient>(),
                provider.GetRequiredService<ActivityTracker>(),
                TimeProvider.System,
                // Only the type: messages may contain local paths.
                ex => logger.LogWarning("Update failed: {Error}.", ex.GetType().Name));
        });
        services.AddSingleton<UpdateViewModel>();
        services.AddSingleton(provider => new SynexApiClient(
            new HttpClient(provider.GetRequiredService<MinimumVersionHandler>())
            {
                BaseAddress = provider.GetRequiredService<Uri>(),
                Timeout = TimeSpan.FromSeconds(30),
            },
            provider.GetRequiredService<ITokenStore>()));

        // Ad images come from third-party hosts, so this client never carries a token.
        services.AddSingleton(provider => new AdFeed(
            provider.GetRequiredService<SynexApiClient>(),
            new HttpClient { Timeout = TimeSpan.FromSeconds(15) },
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Synex", "ads"),
            TimeProvider.System));
        services.AddSingleton<AdSlotViewModel>();

        services.AddSingleton(_ => new GoogleSignInFlow(
            new HttpClient { Timeout = TimeSpan.FromSeconds(30) },
            BuildSettings.GoogleClientId,
            BuildSettings.GoogleClientSecret));

        // Cloud profiles and share codes; the sync bookkeeping sits next to the profiles.
        services.AddSingleton(provider => new SyncLinkStore(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Synex", "profiles", "sync-links.json"),
            provider.GetRequiredService<IFileSystem>()));
        services.AddSingleton<ProfileSyncService>();
        services.AddSingleton<ProfileShareService>();
        services.AddSingleton<ShareViewModel>();

        // Pages are singletons so their state survives switching screens.
        services.AddSingleton<HomePageViewModel>();
        services.AddSingleton<CurrentSettingsPageViewModel>();
        services.AddSingleton<ProfileLibraryPageViewModel>();
        services.AddSingleton<ApplyPageViewModel>();
        services.AddSingleton<DiffPageViewModel>();
        services.AddSingleton<BackupsPageViewModel>();
        services.AddSingleton<AccountPageViewModel>();
        services.AddSingleton<SettingsPageViewModel>();
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<MainWindow>();

        return services;
    }
}

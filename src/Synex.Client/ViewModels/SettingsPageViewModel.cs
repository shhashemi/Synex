using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Motion;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Accounts;
using Synex.Core.Detection;

namespace Synex.Client.ViewModels;

/// <summary>App settings: appearance, folder overrides and language.</summary>
public sealed class SettingsPageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly IMotionService _motion;
    private readonly IUserSettingsStore _store;
    private readonly AccountNameCache _nameCache;
    private readonly PathOverrides _overrides;
    private readonly ILogger<SettingsPageViewModel> _logger;
    private string _steamPath = string.Empty;
    private string _r6Path = string.Empty;
    private string _message = string.Empty;
    private bool _accountLookupAllowed;

    public SettingsPageViewModel(
        ILocalizationService localization,
        IMotionService motion,
        IUserSettingsStore store,
        AccountNameCache nameCache,
        PathOverrides overrides,
        ILogger<SettingsPageViewModel> logger,
        UpdateViewModel update)
    {
        Update = update;
        _localization = localization;
        _motion = motion;
        _store = store;
        _nameCache = nameCache;
        _overrides = overrides;
        _logger = logger;
        SavePathsCommand = new AsyncRelayCommand(SavePathsAsync);
        BrowseSteamCommand = new RelayCommand(() => SteamPath = Browse() ?? SteamPath);
        BrowseR6Command = new RelayCommand(() => R6Path = Browse() ?? R6Path);
        ClearCacheCommand = new RelayCommand(ClearCache);
    }

    public override string Title => _localization.GetString("Nav.Settings");

    public string AppearanceHeader => _localization.GetString("Settings.Appearance");

    public string LightText => _localization.GetString("Settings.Light");

    public string LightNote => _localization.GetString("Settings.LightNote");

    public string PathsHeader => _localization.GetString("Settings.Paths");

    public string PathsNote => _localization.GetString("Settings.PathsNote");

    public string SteamLabel => _localization.GetString("Settings.SteamPath");

    public string R6Label => _localization.GetString("Settings.R6Path");

    public string BrowseText => _localization.GetString("Settings.Browse");

    public string SaveText => _localization.GetString("Settings.SavePaths");

    public string LanguageHeader => _localization.GetString("Settings.Language");

    public string LanguageNote => _localization.GetString("Settings.LanguageNote");

    public string PrivacyHeader => _localization.GetString("Settings.Privacy");

    public string AccountLookupText => _localization.GetString("Settings.AccountLookup");

    public string AccountLookupNote => _localization.GetString("Settings.AccountLookupNote");

    public string ClearCacheText => _localization.GetString("Settings.ClearCache");

    public IRelayCommand ClearCacheCommand { get; }

    public UpdateViewModel Update { get; }

    public IAsyncRelayCommand SavePathsCommand { get; }

    public IRelayCommand BrowseSteamCommand { get; }

    public IRelayCommand BrowseR6Command { get; }

    public bool LightAppearance
    {
        get => _motion.LightAppearanceEnabled;
        set => _ = SetLightAsync(value);
    }

    /// <summary>Edited text; empty means automatic detection.</summary>
    public string SteamPath
    {
        get => _steamPath;
        set => SetProperty(ref _steamPath, value);
    }

    public string R6Path
    {
        get => _r6Path;
        set => SetProperty(ref _r6Path, value);
    }

    /// <summary>Giving or withdrawing consent for R6 name lookups (see R6.4c1). Off by default.</summary>
    public bool AccountLookupAllowed
    {
        get => _accountLookupAllowed;
        set => _ = SetAccountLookupAllowedAsync(value);
    }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public override void OnNavigatedTo()
    {
        SteamPath = _overrides.SteamPath ?? string.Empty;
        R6Path = _overrides.R6DocumentsPath ?? string.Empty;
        Message = string.Empty;
        _ = LoadAccountLookupAllowedAsync();
    }

    private static string? Browse()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog();
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    private async Task SetLightAsync(bool enabled)
    {
        try
        {
            await _motion.SetLightAppearanceAsync(enabled);
        }
        catch (Exception ex)
        {
            _logger.LogError("Saving the appearance failed: {Error}.", ex.GetType().Name);
            Message = _localization.GetString("Settings.SaveFailed");
        }

        OnPropertyChanged(nameof(LightAppearance));
    }

    private async Task LoadAccountLookupAllowedAsync()
    {
        var settings = await _store.LoadAsync();
        _accountLookupAllowed = settings.AccountLookupAllowed;
        OnPropertyChanged(nameof(AccountLookupAllowed));
    }

    // Flipping the toggle is itself the user's explicit choice: on turns consent
    // on directly (no extra confirm, unlike the one-time prompt in R6.4c1), off
    // withdraws it; later lookups re-ask once it's off again.
    private async Task SetAccountLookupAllowedAsync(bool allowed)
    {
        try
        {
            var settings = await _store.LoadAsync();
            await _store.SaveAsync(settings with { AccountLookupAllowed = allowed });
            _accountLookupAllowed = allowed;
        }
        catch (Exception ex)
        {
            _logger.LogError("Saving the account lookup consent failed: {Error}.", ex.GetType().Name);
            Message = _localization.GetString("Settings.SaveFailed");
        }

        OnPropertyChanged(nameof(AccountLookupAllowed));
    }

    private void ClearCache()
    {
        _nameCache.Clear();
        Message = _localization.GetString("Settings.CacheCleared");
    }

    private async Task SavePathsAsync()
    {
        if (!PathOverrideRules.TryNormalize(SteamPath, out var steam)
            || !PathOverrideRules.TryNormalize(R6Path, out var r6))
        {
            Message = _localization.GetString("Settings.BadPath");
            return;
        }

        try
        {
            // Reload first, so other stored choices are not overwritten.
            var settings = await _store.LoadAsync();
            await _store.SaveAsync(settings with { SteamPathOverride = steam, R6DocumentsOverride = r6 });
            _overrides.Set(steam, r6);
            SteamPath = steam ?? string.Empty;
            R6Path = r6 ?? string.Empty;
            Message = _localization.GetString("Settings.Saved");
        }
        catch (Exception ex)
        {
            _logger.LogError("Saving folders failed: {Error}.", ex.GetType().Name);
            Message = _localization.GetString("Settings.SaveFailed");
        }
    }
}

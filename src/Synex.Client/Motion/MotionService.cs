using System.ComponentModel;
using System.Windows;
using Microsoft.Extensions.Logging;
using Synex.Client.Services;

namespace Synex.Client.Motion;

/// <summary>Only implementation: backed by <see cref="IUserSettingsStore"/> and WPF's <see cref="SystemParameters"/>.</summary>
public sealed class MotionService : IMotionService
{
    private readonly IUserSettingsStore _settingsStore;
    private readonly ILogger<MotionService> _logger;
    private UserSettings _settings = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public MotionService(IUserSettingsStore settingsStore, ILogger<MotionService> logger)
    {
        _settingsStore = settingsStore;
        _logger = logger;

        // Fires for ANY SystemParameters property; InitializeAsync hasn't
        // necessarily run yet when Windows broadcasts this, but that's
        // fine, we only ever read AnimationsEnabled fresh off SystemParameters.
        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
    }

    public bool LightAppearanceEnabled => _settings.LightAppearanceEnabled;

    public bool EffectsEnabled => !LightAppearanceEnabled;

    public bool AnimationsEnabled => !LightAppearanceEnabled && SystemParameters.ClientAreaAnimation;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _settings = await _settingsStore.LoadAsync(cancellationToken);
        _logger.LogInformation("Light appearance loaded: {Enabled}.", _settings.LightAppearanceEnabled);
    }

    public async Task SetLightAppearanceAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        if (_settings.LightAppearanceEnabled == enabled)
        {
            return;
        }

        // Reload first: the settings screen also stores folder overrides.
        var stored = await _settingsStore.LoadAsync(cancellationToken);
        _settings = stored with { LightAppearanceEnabled = enabled };
        await _settingsStore.SaveAsync(_settings, cancellationToken);
        _logger.LogInformation("Light appearance changed to {Enabled}.", enabled);

        RaiseChanged(nameof(LightAppearanceEnabled));
        RaiseChanged(nameof(EffectsEnabled));
        RaiseChanged(nameof(AnimationsEnabled));
    }

    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
        {
            RaiseChanged(nameof(AnimationsEnabled));
        }
    }

    private void RaiseChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

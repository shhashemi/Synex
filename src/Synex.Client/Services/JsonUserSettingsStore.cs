using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Synex.Client.Services;

/// <summary>
/// Stores <see cref="UserSettings"/> as JSON under the user's roaming
/// AppData folder. A missing or corrupt file is treated as "no settings
/// yet" rather than a startup failure: the app falls back to defaults and
/// logs a warning.
/// </summary>
public sealed class JsonUserSettingsStore : IUserSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _filePath;
    private readonly ILogger<JsonUserSettingsStore> _logger;

    public JsonUserSettingsStore(ILogger<JsonUserSettingsStore> logger)
        : this(DefaultFilePath(), logger)
    {
    }

    /// <summary>Takes an explicit path so tests (step D-something, if any) can avoid real AppData.</summary>
    public JsonUserSettingsStore(string filePath, ILogger<JsonUserSettingsStore> logger)
    {
        _filePath = filePath;
        _logger = logger;
    }

    private static string DefaultFilePath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Synex",
        "settings.json");

    public async Task<UserSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            return new UserSettings();
        }

        try
        {
            await using var stream = File.OpenRead(_filePath);
            var settings = await JsonSerializer.DeserializeAsync<UserSettings>(stream, JsonOptions, cancellationToken);
            return settings ?? new UserSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not read user settings from {Path}; using defaults.", _filePath);
            return new UserSettings();
        }
    }

    public async Task SaveAsync(UserSettings settings, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, cancellationToken);
    }
}

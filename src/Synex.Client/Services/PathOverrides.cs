namespace Synex.Client.Services;

/// <summary>
/// The user's folder overrides, loaded at startup and changed by the settings
/// screen. Detection reads them on every call.
/// </summary>
public sealed class PathOverrides
{
    /// <summary>Raised after either folder changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Steam install folder, or null to detect it.</summary>
    public string? SteamPath { get; private set; }

    /// <summary>Folder holding the R6 account folders, or null for the Documents default.</summary>
    public string? R6DocumentsPath { get; private set; }

    public void Set(string? steamPath, string? r6DocumentsPath)
    {
        SteamPath = steamPath;
        R6DocumentsPath = r6DocumentsPath;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

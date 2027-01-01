namespace Synex.Core.Updates;

/// <summary>The installer's update mechanism (Velopack in the app); versions are plain strings.</summary>
public interface IUpdateClient
{
    /// <summary>False for a build run from source or a plain folder, which cannot update itself.</summary>
    bool IsInstalled { get; }

    /// <summary>A version downloaded earlier that is not applied yet, or null.</summary>
    string? PendingVersion { get; }

    /// <summary>Returns the newer version on the server, or null if there is none.</summary>
    Task<string?> CheckAsync(CancellationToken cancellationToken);

    /// <summary>Downloads the version found by the last <see cref="CheckAsync"/>.</summary>
    Task DownloadAsync(CancellationToken cancellationToken);

    /// <summary>Installs the downloaded version now and restarts the app.</summary>
    void ApplyAndRestart();

    /// <summary>Installs the downloaded version after the app exits. Call only while exiting.</summary>
    void ApplyOnExit();
}

using System.Windows;

namespace Synex.Client.Services;

/// <summary>Keeps a window on screen: normal state, fitted and centered in the primary working area.</summary>
public static class WindowPlacement
{
    /// <summary>Call before <see cref="Window.Show"/>.</summary>
    public static void FitToWorkingArea(Window window)
    {
        var area = SystemParameters.WorkArea;

        window.WindowState = WindowState.Normal;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.MinWidth = Math.Min(window.MinWidth, area.Width);
        window.MinHeight = Math.Min(window.MinHeight, area.Height);
        window.Width = Math.Min(window.Width, area.Width);
        window.Height = Math.Min(window.Height, area.Height);
        window.Left = area.Left + ((area.Width - window.Width) / 2);
        window.Top = area.Top + ((area.Height - window.Height) / 2);
    }
}

using System.Windows;

namespace Synex.Client.Services;

/// <summary>Asks a yes/no question before a destructive action.</summary>
public interface IConfirmDialog
{
    bool Confirm(string title, string message);
}

/// <summary>A right-to-left Windows message box whose default answer is "no".</summary>
public sealed class ConfirmDialog : IConfirmDialog
{
    public bool Confirm(string title, string message) => MessageBox.Show(
        Application.Current.MainWindow,
        message,
        title,
        MessageBoxButton.YesNo,
        MessageBoxImage.Warning,
        MessageBoxResult.No,
        MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign) == MessageBoxResult.Yes;
}

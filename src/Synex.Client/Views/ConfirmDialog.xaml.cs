using System.Windows;

namespace Synex.Client.Views;

/// <summary>Themed yes/no question. Cancel/Escape/Enter all resolve to "no" via IsCancel/IsDefault on that button.</summary>
public partial class ConfirmDialog : Window
{
    public ConfirmDialog()
    {
        InitializeComponent();
    }

    private void OnYes(object sender, RoutedEventArgs e) => DialogResult = true;
}

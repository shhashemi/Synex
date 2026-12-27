using System.Windows;

namespace Synex.Client.Views;

/// <summary>Name prompt for saving a profile. Cancel is handled by IsCancel.</summary>
public partial class SaveProfileDialog : Window
{
    public SaveProfileDialog()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    private void OnSave(object sender, RoutedEventArgs e) => DialogResult = true;
}

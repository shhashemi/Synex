using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Synex.Client.ViewModels;

namespace Synex.Client.Views;

/// <summary>Game and account picker; behavior is in the view model.</summary>
public partial class GamePickerView : UserControl
{
    public GamePickerView()
    {
        InitializeComponent();
    }

    // The row's own buttons mark their clicks and keys handled, so only the row
    // itself gets here.
    private void OnAccountClick(object sender, MouseButtonEventArgs e) => OpenAccount(sender, e);

    private void OnAccountKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space)
        {
            OpenAccount(sender, e);
        }
    }

    private void OpenAccount(object sender, RoutedEventArgs e)
    {
        if (DataContext is HomePageViewModel page
            && sender is ListBoxItem { IsSelected: true, DataContext: AccountItem item })
        {
            e.Handled = true;
            page.OpenAccountCommand.Execute(item);
        }
    }
}

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Azuser.Client.Views.Explorer;

public partial class ConfirmDelete : Window
{
    public ConfirmDelete() => InitializeComponent();

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
    private void Confirm(object? sender, RoutedEventArgs e) => Close(true);
}

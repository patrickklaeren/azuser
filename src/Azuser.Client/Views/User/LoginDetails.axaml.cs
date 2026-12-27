using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Azuser.Client.Views.User;

public partial class LoginDetails : Window
{
    public LoginDetails() => InitializeComponent();

    private LoginDetailsViewModel Model => (LoginDetailsViewModel)DataContext!;

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (Model.IsNew)
            User.Focus();
        else
            DatabaseList.SelectedIndex = 0;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (Model.IsBusy)
            e.Cancel = true;
        base.OnClosing(e);
    }

    private async void SelectDatabase(object? sender, SelectionChangedEventArgs e)
    {
        if (DatabaseList.SelectedItem is DatabaseViewModel db)
        {
            Model.SelectedDatabase = db;
            await Model.LoadRolesAsync();
        }
    }

    private async void CreateLogin(object? sender, RoutedEventArgs e)
    {
        await Model.CreateAsync();
        if (!Model.IsNew)
            DatabaseList.SelectedIndex = 0;
    }

    private async void SaveRoles(object? sender, RoutedEventArgs e)
    {
        await Model.SaveAsync();
        if (Model.Error is null)
            Close();
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close();
}

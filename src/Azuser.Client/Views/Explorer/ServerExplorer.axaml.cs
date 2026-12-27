using Avalonia.Controls;
using Avalonia.Interactivity;
using Azuser.Client.Views.User;

namespace Azuser.Client.Views.Explorer;

public partial class ServerExplorer : UserControl
{
    public ServerExplorer() => InitializeComponent();

    private ServerExplorerViewModel Model => (ServerExplorerViewModel)DataContext!;
    private Window Owner => (Window)TopLevel.GetTopLevel(this)!;

    private async void AddLogin(object? sender, RoutedEventArgs e) => await OpenEditorAsync(null);

    private async void EditLogin(object? sender, RoutedEventArgs e)
    {
        if (Model.SelectedLogin is { } login)
            await OpenEditorAsync(login.Name);
    }

    private async Task OpenEditorAsync(string? name)
    {
        var editor = Model.CreateEditor(name);
        await new LoginDetails { DataContext = editor }.ShowDialog(Owner);
        if (editor.CreatedLogin)
            await Model.RefreshAsync();
    }

    private async void DeleteLogin(object? sender, RoutedEventArgs e) =>
        await Model.DeleteAsync(name => new ConfirmDelete { DataContext = name }.ShowDialog<bool>(Owner));
}

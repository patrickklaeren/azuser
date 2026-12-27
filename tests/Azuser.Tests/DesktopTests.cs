using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Azuser.Client;
using Azuser.Client.Helpers;
using Azuser.Client.Views.Explorer;
using Azuser.Client.Views.Login;
using Azuser.Client.Views.Shell;
using Azuser.Client.Views.User;
using Azuser.Services.Model;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Azuser.Tests.DesktopTests))]

namespace Azuser.Tests;

public class DesktopTests
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    [AvaloniaFact]
    public async Task AddingALoginOpensItsRolesAndDeletionRequiresConfirmation()
    {
        var service = new FakeDatabaseService { Databases = [new("Sales")] };
        var model = new ServerExplorerViewModel(service, new("sql.example", "admin", "secret"), () => { });
        await model.RefreshAsync();
        var explorer = new ServerExplorer { DataContext = model };
        var shell = new Window { Content = explorer, Width = 760, Height = 500 };
        try
        {
            shell.Show();
            Dispatcher.UIThread.RunJobs();
            Click(shell, FindButton(shell, "Add login"));
            var editor = Assert.IsType<LoginDetails>(Assert.Single(shell.OwnedWindows));
            editor.FindControl<TextBox>("User")!.Text = "Reports";
            var passwords = editor.GetVisualDescendants().OfType<TextBox>().Where(t => t.PasswordChar != '\0').ToList();
            Assert.Equal(2, passwords.Count);
            passwords.ForEach(box => box.Text = "new password");
            Click(editor, FindButton(editor, "Create login"));
            Assert.Equal("Reports", Assert.Single(service.Logins).Name);
            Assert.False(Assert.IsType<LoginDetailsViewModel>(editor.DataContext).IsNew);
            Click(editor, FindButton(editor, "Cancel"));
            Assert.Single(model.Logins);

            explorer.FindControl<DataGrid>("LoginTable")!.SelectedIndex = 0;
            Click(shell, FindButton(shell, "Delete login"));
            var dialog = Assert.IsType<ConfirmDelete>(Assert.Single(shell.OwnedWindows));
            Assert.Equal("Reports", dialog.DataContext);
            Assert.Single(service.Logins);
            Click(dialog, FindButton(dialog, "Delete login"));
            Assert.Empty(service.Logins);
        }
        finally
        {
            shell.Close();
        }
    }

    [AvaloniaFact]
    public void CanConnectBrowseEditRolesAndDisconnect()
    {
        var profile = Directory.CreateTempSubdirectory();
        var service = new FakeDatabaseService
        {
            Databases = [new("Accounts"), new("Sales")],
            Logins = [new("reporting", 4, false, DateTime.Today, DateTime.Today, "Sales")],
            Roles = { ["Accounts"] = DatabaseRole.Supported.Keys.Select(role => new DatabaseRole(role)).ToList() }
        };
        var shell = new Shell(service, new LoginSettings(profile.FullName));
        try
        {
            shell.Show();
            Dispatcher.UIThread.RunJobs();
            var login = Assert.IsType<Login>(shell.Content);
            login.FindControl<TextBox>("Server")!.Text = "sql.example";
            login.FindControl<TextBox>("User")!.Text = "admin";
            var password = login.FindControl<TextBox>("Password")!;
            Assert.NotEqual('\0', password.PasswordChar);
            password.Text = "secret";
            Click(shell, login.FindControl<Button>("Connect")!);

            var explorer = Assert.IsType<ServerExplorer>(shell.Content);
            var grid = explorer.FindControl<DataGrid>("LoginTable")!;
            grid.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("reporting", Assert.IsType<ServerLogin>(grid.SelectedItem).Name);
            Click(shell, FindButton(shell, "Edit roles"));

            var editor = Assert.IsType<LoginDetails>(Assert.Single(shell.OwnedWindows));
            var reader = editor.GetVisualDescendants().OfType<CheckBox>()
                .Single(c => c.Content as string == "Data Reader");
            Click(editor, reader);
            Click(editor, FindButton(editor, "Save roles"));
            Assert.Equal(("Accounts", "db_datareader", true), Assert.Single(service.RoleChanges));
            Assert.Empty(shell.OwnedWindows);
            Click(shell, FindButton(shell, "Disconnect"));
            Assert.IsType<Login>(shell.Content);
        }
        finally
        {
            shell.Close();
            profile.Delete(recursive: true);
        }
    }

    private static Button FindButton(Window window, string text) =>
        window.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == text);

    private static void Click(Window window, Button button)
    {
        Dispatcher.UIThread.RunJobs();
        var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}

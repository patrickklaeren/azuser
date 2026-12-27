using System.Reflection;
using Avalonia.Controls;
using Azuser.Client.DatabaseScopes;
using Azuser.Client.Helpers;
using Azuser.Client.Views.Explorer;
using Azuser.Client.Views.Login;
using Azuser.Services;

namespace Azuser.Client.Views.Shell;

public sealed class Shell : Window
{
    private readonly IDatabaseService _service;
    private readonly LoginSettings _settings;

    public Shell(IDatabaseService service, LoginSettings settings)
    {
        _service = service;
        _settings = settings;
        var version = typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Title = $"Azuser  ·  v{version.Split('+')[0]}";
        Width = 980;
        Height = 640;
        MinWidth = 760;
        MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowLogin();
    }

    private void ShowLogin() =>
        Content = new Login.Login { DataContext = new LoginViewModel(_service, _settings, ShowExplorerAsync) };

    private async Task ShowExplorerAsync(ConnectionScope connection)
    {
        var explorer = new ServerExplorerViewModel(_service, connection, ShowLogin);
        Content = new ServerExplorer { DataContext = explorer };
        await explorer.RefreshAsync();
    }
}

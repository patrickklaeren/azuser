using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Azuser.Client.Helpers;
using Azuser.Client.Views.Shell;
using Azuser.Services;

namespace Azuser.Client;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var directory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            desktop.MainWindow = new Shell(new DatabaseService(), new LoginSettings(directory));
        }

        base.OnFrameworkInitializationCompleted();
    }
}

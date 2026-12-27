using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Azuser.Client.Views.Login;

public partial class Login : UserControl
{
    public Login() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        var firstEmpty = string.IsNullOrWhiteSpace(Server.Text) ? Server :
            string.IsNullOrWhiteSpace(User.Text) ? User : Password;
        firstEmpty.Focus();
    }
}

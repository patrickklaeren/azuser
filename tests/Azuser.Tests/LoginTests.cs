using Azuser.Client.DatabaseScopes;
using Azuser.Client.Helpers;
using Azuser.Client.Views.Explorer;
using Azuser.Client.Views.Login;
using Xunit;

namespace Azuser.Tests;

public sealed class LoginTests : IDisposable
{
    private readonly DirectoryInfo _profile = Directory.CreateTempSubdirectory();
    private readonly FakeDatabaseService _service = new();

    public void Dispose() => _profile.Delete(recursive: true);

    [Fact]
    public async Task MissingOrRejectedCredentialsKeepTheLoginFormOpen()
    {
        var settings = new LoginSettings(_profile.FullName);
        var connected = false;
        var form = new LoginViewModel(_service, settings, _ =>
        {
            connected = true;
            return Task.CompletedTask;
        }) { ServerAddress = "sql.example", Username = "admin", Password = " " };

        await form.ConnectAsync();
        Assert.Equal(0, _service.ConnectionAttempts);
        Assert.NotNull(form.Error);

        _service.Connection = new(false, "Login denied");
        form.Password = "incorrect";
        await form.ConnectAsync();
        Assert.Equal("Login denied", form.Error);
        Assert.False(connected);
        Assert.False(form.IsBusy);
        Assert.Null(settings.Load());
    }

    [Fact]
    public async Task SuccessfulConnectionRemembersOnlyServerAndUsernameUntilUnchecked()
    {
        var settings = new LoginSettings(_profile.FullName);
        ConnectionScope? session = null;
        var form = new LoginViewModel(_service, settings, connection =>
        {
            session = connection;
            return Task.CompletedTask;
        }) { ServerAddress = " sql.example ", Username = "Admin", Password = " secret " };

        await form.ConnectAsync();
        Assert.Equal(" secret ", session?.Password);
        Assert.Null(form.Password);
        Assert.Equal(new RememberedLogin("sql.example", "Admin"), settings.Load());
        var file = Assert.Single(_profile.GetFiles("*.json", SearchOption.AllDirectories));
        Assert.DoesNotContain("secret", File.ReadAllText(file.FullName));

        var next = new LoginViewModel(_service, settings, _ => Task.CompletedTask);
        Assert.Equal("sql.example", next.ServerAddress);
        Assert.Equal("Admin", next.Username);
        Assert.Null(next.Password);
        next.Remember = false;
        next.Password = "secret";
        await next.ConnectAsync();
        Assert.Null(settings.Load());
    }

    [Fact]
    public async Task ExplorerProtectsCurrentLoginAndRequiresConfirmationForOthers()
    {
        _service.Databases = [new("Sales")];
        _service.Logins = [new("ADMIN", 1, false, default, default, "master"),
                           new("reporting", 2, false, default, default, "Sales")];
        var disconnected = false;
        var explorer = new ServerExplorerViewModel(_service, new("sql.example", "admin", "password"),
            () => disconnected = true);
        await explorer.RefreshAsync();
        Assert.Equal("Sales", Assert.Single(explorer.Databases).Name);
        Assert.False(explorer.CanEdit);
        explorer.SelectedLogin = explorer.Logins[0];
        Assert.False(explorer.CanDelete);
        await explorer.DeleteAsync(_ => throw new InvalidOperationException("Cannot delete current login"));

        explorer.SelectedLogin = explorer.Logins[1];
        Assert.True(explorer.CanDelete);
        await explorer.DeleteAsync(_ => Task.FromResult(false));
        Assert.Equal(2, _service.Logins.Count);
        await explorer.DeleteAsync(name => Task.FromResult(name == "reporting"));
        Assert.Equal("ADMIN", Assert.Single(_service.Logins).Name);
        Assert.Single(explorer.Logins);
        Assert.Null(explorer.SelectedLogin);

        explorer.Disconnect();
        Assert.True(disconnected);
    }
}

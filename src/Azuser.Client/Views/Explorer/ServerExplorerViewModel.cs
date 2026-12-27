using Azuser.Client.DatabaseScopes;
using Azuser.Client.Views.User;
using Azuser.Services;
using Azuser.Services.Model;

namespace Azuser.Client.Views.Explorer;

public sealed class ServerExplorerViewModel(IDatabaseService service, ConnectionScope connection,
    Action disconnect) : BusyViewModel
{
    public string ServerAddress => connection.ServerAddress;
    public string Username => connection.Username;

    public List<ServerLogin> Logins { get; private set => Set(ref field, value); } = [];
    public List<Database> Databases { get; private set => Set(ref field, value); } = [];
    public ServerLogin? SelectedLogin
    {
        get;
        set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(CanEdit));
                Notify(nameof(CanDelete));
            }
        }
    }

    public bool CanEdit => SelectedLogin is not null;
    public bool CanDelete => SelectedLogin is { } selected &&
        !string.Equals(selected.Name, Username, StringComparison.OrdinalIgnoreCase);

    public void Disconnect() => disconnect();

    public Task RefreshAsync() => RunAsync("Could not refresh the server.", async () =>
    {
        var databases = await service.GetDatabasesForServerAsync(ServerAddress, Username, connection.Password);
        var logins = await service.GetLoginsForServerAsync(ServerAddress, Username, connection.Password);
        SelectedLogin = null;
        Databases = databases;
        Logins = logins;
    });

    public LoginDetailsViewModel CreateEditor(string? login) => new(service, connection, Databases, login);

    public async Task DeleteAsync(Func<string, Task<bool>> confirm)
    {
        if (IsBusy || !CanDelete || SelectedLogin is not { } login || !await confirm(login.Name))
            return;

        await RunAsync("Could not delete the login.", async () =>
        {
            var result = await service.DeleteLoginAsync(ServerAddress, Username, connection.Password, login.Name);
            if (!result.IsSuccessful)
            {
                Error = result.Message;
                return;
            }

            SelectedLogin = null;
            Logins = Logins.Where(item => item != login).ToList();
        });
    }
}

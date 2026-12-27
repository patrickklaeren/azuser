using Azuser.Client.DatabaseScopes;
using Azuser.Client.Helpers;
using Azuser.Services;

namespace Azuser.Client.Views.Login;

public sealed class LoginViewModel : BusyViewModel
{
    private readonly IDatabaseService _service;
    private readonly LoginSettings _settings;
    private readonly Func<ConnectionScope, Task> _connected;

    public LoginViewModel(IDatabaseService service, LoginSettings settings, Func<ConnectionScope, Task> connected)
    {
        _service = service;
        _settings = settings;
        _connected = connected;

        var saved = settings.Load();
        ServerAddress = saved?.ServerAddress;
        Username = saved?.Username;
    }

    public string? ServerAddress { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set => Set(ref field, value); }
    public bool Remember { get; set; } = true;

    public Task ConnectAsync() => RunAsync("Could not connect.", async () =>
    {
        var server = ServerAddress?.Trim();
        var user = Username?.Trim();
        var password = Password;
        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(user) ||
            string.IsNullOrWhiteSpace(password))
        {
            Error = "Enter a server address, username and password.";
            return;
        }

        var result = await _service.ValidateConnectionAsync(server, user, password);
        if (!result.IsSuccessful)
        {
            Error = result.Message;
            return;
        }

        try
        {
            _settings.Save(Remember ? new RememberedLogin(server, user) : null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A read-only profile must not prevent a connection.
        }

        Password = null;
        await _connected(new ConnectionScope(server, user, password));
    });
}

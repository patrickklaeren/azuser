using Azuser.Services;
using Azuser.Services.Model;

namespace Azuser.Tests;

internal sealed class FakeDatabaseService : IDatabaseService
{
    public ConnectionResult Connection { get; set; } = new(true);
    public int ConnectionAttempts { get; private set; }
    public List<Database> Databases { get; set; } = [];
    public List<ServerLogin> Logins { get; set; } = [];
    public Dictionary<string, List<DatabaseRole>> Roles { get; set; } = [];
    public List<(string Database, string Role, bool Added)> RoleChanges { get; } = [];
    public Func<string, string, bool, OperationResult>? ChangeRole { get; set; }

    public Task<ConnectionResult> ValidateConnectionAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default)
    {
        ConnectionAttempts++;
        return Task.FromResult(Connection);
    }

    public Task<List<Database>> GetDatabasesForServerAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default) => Task.FromResult(Databases.ToList());

    public Task<List<ServerLogin>> GetLoginsForServerAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default) => Task.FromResult(Logins.ToList());

    public Task<List<DatabaseRole>> GetRolesForUserInDatabaseAsync(string serverAddress, string username,
        string password, string catalog, string loginUsername, CancellationToken cancellationToken = default) =>
        Task.FromResult(Roles.GetValueOrDefault(catalog) ?? []);

    public Task<OperationResult> AddLoginAsync(string serverAddress, string username, string password,
        string loginUsername, string loginPassword, CancellationToken cancellationToken = default)
    {
        Logins.Add(new(loginUsername, Logins.Count + 1, false, DateTime.Today, DateTime.Today, "master"));
        return Task.FromResult(new OperationResult(true));
    }

    public Task<OperationResult> DeleteLoginAsync(string serverAddress, string username, string password,
        string loginUsername, CancellationToken cancellationToken = default)
    {
        Logins.RemoveAll(login => login.Name == loginUsername);
        return Task.FromResult(new OperationResult(true));
    }

    public Task<OperationResult> AddRoleForUserAsync(string serverAddress, string username, string password,
        string catalog, string loginUsername, string roleName, CancellationToken cancellationToken = default) =>
        ApplyRole(catalog, roleName, true);

    public Task<OperationResult> DeleteRoleForUserAsync(string serverAddress, string username, string password,
        string catalog, string loginUsername, string roleName, CancellationToken cancellationToken = default) =>
        ApplyRole(catalog, roleName, false);

    private Task<OperationResult> ApplyRole(string database, string role, bool added)
    {
        RoleChanges.Add((database, role, added));
        return Task.FromResult(ChangeRole?.Invoke(database, role, added) ?? new OperationResult(true));
    }
}

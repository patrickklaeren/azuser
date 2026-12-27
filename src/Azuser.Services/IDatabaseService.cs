using Azuser.Services.Model;

namespace Azuser.Services;

public interface IDatabaseService
{
    Task<ConnectionResult> ValidateConnectionAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default);

    Task<List<Database>> GetDatabasesForServerAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default);

    Task<List<ServerLogin>> GetLoginsForServerAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default);

    Task<List<DatabaseRole>> GetRolesForUserInDatabaseAsync(string serverAddress, string username, string password,
        string catalog, string loginUsername, CancellationToken cancellationToken = default);

    Task<OperationResult> AddLoginAsync(string serverAddress, string username, string password,
        string loginUsername, string loginPassword, CancellationToken cancellationToken = default);

    Task<OperationResult> DeleteLoginAsync(string serverAddress, string username, string password,
        string loginUsername, CancellationToken cancellationToken = default);

    Task<OperationResult> AddRoleForUserAsync(string serverAddress, string username, string password,
        string catalog, string loginUsername, string roleName, CancellationToken cancellationToken = default);

    Task<OperationResult> DeleteRoleForUserAsync(string serverAddress, string username, string password,
        string catalog, string loginUsername, string roleName, CancellationToken cancellationToken = default);
}

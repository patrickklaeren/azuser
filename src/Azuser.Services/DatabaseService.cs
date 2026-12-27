using System.Data;
using Azuser.Services.Helpers;
using Azuser.Services.Model;
using Microsoft.Data.SqlClient;

namespace Azuser.Services;

public sealed class DatabaseService : IDatabaseService
{
    public async Task<ConnectionResult> ValidateConnectionAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection(serverAddress, username, password);
        try
        {
            await connection.OpenAsync(cancellationToken);
            return new ConnectionResult(true);
        }
        catch (SqlException ex) when (ex.Number == 40615)
        {
            return new ConnectionResult(false, "The Azure SQL firewall does not allow connections from this IP address.");
        }
        catch (SqlException ex) when (ex.Number == 18456)
        {
            return new ConnectionResult(false, "Login failed. Check the username and password.");
        }
        catch (SqlException ex)
        {
            return new ConnectionResult(false,
                $"Could not connect to SQL Server (error {ex.Number}). Check the server address, network access and TLS certificate.");
        }
    }

    public async Task<List<Database>> GetDatabasesForServerAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection(serverAddress, username, password);
        await connection.OpenAsync(cancellationToken);
        using var command = new SqlCommand("SELECT name FROM sys.databases ORDER BY name", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var databases = new List<Database>();
        while (await reader.ReadAsync(cancellationToken))
            databases.Add(new Database(reader.GetString(0)));

        return databases;
    }

    public async Task<List<ServerLogin>> GetLoginsForServerAsync(string serverAddress, string username, string password,
        CancellationToken cancellationToken = default)
    {
        const string query = """
            SELECT name, principal_id, CAST(is_disabled AS bit), create_date, modify_date, default_database_name
            FROM sys.sql_logins
            ORDER BY name
            """;

        await using var connection = CreateConnection(serverAddress, username, password);
        await connection.OpenAsync(cancellationToken);
        using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var logins = new List<ServerLogin>();
        while (await reader.ReadAsync(cancellationToken))
        {
            logins.Add(new ServerLogin(reader.GetString(0), reader.GetInt32(1), reader.GetBoolean(2),
                reader.GetDateTime(3), reader.GetDateTime(4), reader.IsDBNull(5) ? "" : reader.GetString(5)));
        }

        return logins;
    }

    public async Task<OperationResult> AddLoginAsync(string serverAddress, string username, string password,
        string loginUsername, string loginPassword, CancellationToken cancellationToken = default)
    {
        if (!IsValidLoginField(loginUsername) || !IsValidLoginField(loginPassword))
            return new OperationResult(false, "Login names and passwords can contain up to 128 characters and no null characters.");

        await using var connection = CreateConnection(serverAddress, username, password);
        await connection.OpenAsync(cancellationToken);
        using var command = new SqlCommand(SqlStatements.CreateLogin(loginUsername, loginPassword), connection);
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
            return new OperationResult(true);
        }
        catch (SqlException ex)
        {
            // CREATE LOGIN embeds the password, so never display server text from this batch.
            var message = ex.Number switch
            {
                15025 => "A login with this name already exists.",
                15118 => "The password does not meet the server's password policy.",
                _ => $"Could not create the login (SQL Server error {ex.Number})."
            };
            return new OperationResult(false, message);
        }
    }

    public async Task<OperationResult> DeleteLoginAsync(string serverAddress, string username, string password,
        string loginUsername, CancellationToken cancellationToken = default)
    {
        if (!IsValidLoginField(loginUsername))
            return new OperationResult(false, "Invalid login name.");

        await using var connection = CreateConnection(serverAddress, username, password);
        await connection.OpenAsync(cancellationToken);
        using var command = new SqlCommand(SqlStatements.DropLogin(loginUsername), connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return new OperationResult(true);
    }

    public async Task<List<DatabaseRole>> GetRolesForUserInDatabaseAsync(string serverAddress, string username,
        string password, string catalog, string loginUsername, CancellationToken cancellationToken = default)
    {
        const string query = """
            SELECT r.name
            FROM sys.database_role_members m
            INNER JOIN sys.database_principals r ON r.principal_id = m.role_principal_id
            WHERE m.member_principal_id = @id
            """;

        if (!IsValidLoginField(loginUsername))
            throw new ArgumentException("Invalid login name.", nameof(loginUsername));

        await using var connection = CreateConnection(serverAddress, username, password, catalog);
        var loginSid = await GetLoginSidAsync(serverAddress, username, password, loginUsername, cancellationToken);
        await connection.OpenAsync(cancellationToken);
        var principalId = await GetMappedUserIdAsync(connection, null, loginUsername, loginSid, cancellationToken);

        var memberships = new HashSet<string>();
        if (principalId is not null)
        {
            using var command = new SqlCommand(query, connection);
            command.Parameters.Add("@id", SqlDbType.Int).Value = principalId;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                memberships.Add(reader.GetString(0));
        }

        return DatabaseRole.Supported.Keys.Select(name => new DatabaseRole(name, memberships.Contains(name))).ToList();
    }

    public Task<OperationResult> AddRoleForUserAsync(string serverAddress, string username, string password,
        string catalog, string loginUsername, string roleName, CancellationToken cancellationToken = default) =>
        ChangeRoleAsync(serverAddress, username, password, catalog, loginUsername, roleName, add: true, cancellationToken);

    public Task<OperationResult> DeleteRoleForUserAsync(string serverAddress, string username, string password,
        string catalog, string loginUsername, string roleName, CancellationToken cancellationToken = default) =>
        ChangeRoleAsync(serverAddress, username, password, catalog, loginUsername, roleName, add: false, cancellationToken);

    private static async Task<OperationResult> ChangeRoleAsync(string serverAddress, string username, string password,
        string catalog, string loginUsername, string roleName, bool add, CancellationToken cancellationToken)
    {
        if (!IsValidLoginField(loginUsername))
            return new OperationResult(false, "Invalid login name.");

        if (!DatabaseRole.Supported.ContainsKey(roleName))
            return new OperationResult(false, "Unsupported database role.");

        await using var connection = CreateConnection(serverAddress, username, password, catalog);
        var loginSid = await GetLoginSidAsync(serverAddress, username, password, loginUsername, cancellationToken);
        await connection.OpenAsync(cancellationToken);

        // Keep the database user and its role membership in sync if either operation fails.
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var principalId = await GetMappedUserIdAsync(connection, transaction, loginUsername, loginSid, cancellationToken);

        if (add)
        {
            if (principalId is null)
            {
                await ExecuteAsync(SqlStatements.CreateUser(loginUsername));
                if (await GetMappedUserIdAsync(connection, transaction, loginUsername, loginSid, cancellationToken) is null)
                    return new OperationResult(false, "Could not verify the new database user.");
            }

            await ExecuteAsync(SqlStatements.AddRole(loginUsername, roleName));
        }
        else
        {
            if (principalId is null)
                return new OperationResult(false, "No database user is mapped to this login.");

            await ExecuteAsync(SqlStatements.DropRole(loginUsername, roleName));

            // Count all roles, including custom roles that the UI does not show.
            const string countRoles = "SELECT COUNT(*) FROM sys.database_role_members WHERE member_principal_id = @id";
            using var count = new SqlCommand(countRoles, connection, transaction);
            count.Parameters.Add("@id", SqlDbType.Int).Value = principalId;
            if (await count.ExecuteScalarAsync(cancellationToken) is 0)
                await ExecuteAsync(SqlStatements.DropUser(loginUsername));
        }

        await transaction.CommitAsync(cancellationToken);
        return new OperationResult(true);

        async Task ExecuteAsync(string sql)
        {
            using var command = new SqlCommand(sql, connection, transaction);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task<byte[]> GetLoginSidAsync(string serverAddress, string username, string password,
        string loginUsername, CancellationToken cancellationToken)
    {
        // Azure SQL Database exposes SQL logins in master. A recreated login can have a new SID.
        await using var master = CreateConnection(serverAddress, username, password);
        await master.OpenAsync(cancellationToken);
        using var command = new SqlCommand("SELECT sid FROM sys.sql_logins WHERE name = @loginUsername", master);
        command.Parameters.Add("@loginUsername", SqlDbType.NVarChar, 128).Value = loginUsername;
        return await command.ExecuteScalarAsync(cancellationToken) as byte[]
            ?? throw new InvalidOperationException("The SQL login no longer exists or you cannot view it in master.");
    }

    private static async Task<int?> GetMappedUserIdAsync(SqlConnection connection, SqlTransaction? transaction,
        string loginUsername, byte[] loginSid, CancellationToken cancellationToken)
    {
        const string query = """
            SELECT principal_id, CASE WHEN type = 'S' AND authentication_type = 1 THEN sid END
            FROM sys.database_principals WHERE name = @loginUsername
            """;
        using var command = new SqlCommand(query, connection, transaction);
        command.Parameters.Add("@loginUsername", SqlDbType.NVarChar, 128).Value = loginUsername;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        EnsureLoginMatchesUser(loginSid, reader.GetValue(1) as byte[], connection.Database);
        return reader.GetInt32(0);
    }

    internal static void EnsureLoginMatchesUser(byte[] loginSid, byte[]? userSid, string catalog)
    {
        if (userSid is null || !loginSid.AsSpan().SequenceEqual(userSid))
            throw new InvalidOperationException(
                $"A principal with the same name exists in '{catalog}' but is not mapped to this login. Check the user mapping before editing roles.");
    }

    private static SqlConnection CreateConnection(string serverAddress, string username, string password,
        string catalog = "master") =>
        new(ConnectionStringBuilder.FromCredentials(serverAddress, username, password, catalog));

    private static bool IsValidLoginField(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return value.Length <= 128 && !value.Contains('\0');
    }
}

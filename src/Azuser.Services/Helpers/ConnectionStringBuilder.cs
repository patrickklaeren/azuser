using Microsoft.Data.SqlClient;

namespace Azuser.Services.Helpers;

internal static class ConnectionStringBuilder
{
    internal static string FromCredentials(string serverAddress, string username, string password, string startupDatabase = "master")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serverAddress);
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(startupDatabase);

        return new SqlConnectionStringBuilder
        {
            DataSource = serverAddress,
            UserID = username,
            Password = password,
            InitialCatalog = startupDatabase,
            Encrypt = SqlConnectionEncryptOption.Mandatory,
            TrustServerCertificate = false,
        }.ConnectionString;
    }
}

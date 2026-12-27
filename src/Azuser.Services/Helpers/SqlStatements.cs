namespace Azuser.Services.Helpers;

internal static class SqlStatements
{
    // SQL Server requires identifiers and the CREATE LOGIN password to be literals.
    // Escape each according to its own T-SQL delimiter.
    private static string Identifier(string name) => $"[{name.Replace("]", "]]")}]";

    internal static string CreateLogin(string loginUsername, string loginPassword) =>
        $"CREATE LOGIN {Identifier(loginUsername)} WITH PASSWORD = N'{loginPassword.Replace("'", "''")}'";

    internal static string DropLogin(string loginUsername) => $"DROP LOGIN {Identifier(loginUsername)}";

    internal static string CreateUser(string loginUsername) =>
        $"CREATE USER {Identifier(loginUsername)} FOR LOGIN {Identifier(loginUsername)}";

    internal static string DropUser(string loginUsername) => $"DROP USER {Identifier(loginUsername)}";

    internal static string AddRole(string loginUsername, string roleName) =>
        $"ALTER ROLE {Identifier(roleName)} ADD MEMBER {Identifier(loginUsername)}";

    internal static string DropRole(string loginUsername, string roleName) =>
        $"ALTER ROLE {Identifier(roleName)} DROP MEMBER {Identifier(loginUsername)}";
}

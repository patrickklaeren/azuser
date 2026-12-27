namespace Azuser.Services.Model;

public sealed class DatabaseRole
{
    internal static IReadOnlyDictionary<string, string> Supported { get; } = new Dictionary<string, string>
    {
        ["db_owner"] = "Owner",
        ["db_accessadmin"] = "Access Admin",
        ["db_securityadmin"] = "Security Admin",
        ["db_ddladmin"] = "DDL Admin",
        ["db_backupoperator"] = "Backup Operator",
        ["db_datareader"] = "Data Reader",
        ["db_datawriter"] = "Data Writer",
        ["db_denydatareader"] = "Deny Data Reader",
        ["db_denydatawriter"] = "Deny Data Writer",
    };

    public DatabaseRole(string rawSqlRoleName, bool value = false)
    {
        if (!Supported.TryGetValue(rawSqlRoleName, out var name))
            throw new ArgumentOutOfRangeException(nameof(rawSqlRoleName));

        RawSqlRoleName = rawSqlRoleName;
        Name = name;
        Value = value;
    }

    public string RawSqlRoleName { get; }
    public string Name { get; }
    public bool Value { get; }
}

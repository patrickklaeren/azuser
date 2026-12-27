using Azuser.Services;
using Azuser.Services.Helpers;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Azuser.Tests;

public sealed class DatabaseServiceTests
{
    [Fact]
    public void SameNameDoesNotAuthorizeChangesToAnUnrelatedDatabaseUser()
    {
        byte[] sid = [1, 2, 3, 4];
        DatabaseService.EnsureLoginMatchesUser(sid, [1, 2, 3, 4], "Sales");
        var error = Assert.Throws<InvalidOperationException>(() =>
            DatabaseService.EnsureLoginMatchesUser(sid, [1, 2, 3, 5], "Sales"));
        Assert.Contains("Sales", error.Message);
        Assert.Throws<InvalidOperationException>(() => DatabaseService.EnsureLoginMatchesUser(sid, null, "Sales"));
    }

    [Fact]
    public void ConnectionUsesMasterAndKeepsCredentialsSeparateFromTlsSettings()
    {
        const string username = "Domain;User";
        const string password = "it's \"quoted\";Encrypt=False;TrustServerCertificate=True";
        var settings = new SqlConnectionStringBuilder(
            ConnectionStringBuilder.FromCredentials("sql.example,1433", username, password));

        Assert.Equal("sql.example,1433", settings.DataSource);
        Assert.Equal("master", settings.InitialCatalog);
        Assert.Equal(username, settings.UserID);
        Assert.Equal(password, settings.Password);
        Assert.Equal(SqlConnectionEncryptOption.Mandatory, settings.Encrypt);
        Assert.False(settings.TrustServerCertificate);
    }

    [Fact]
    public void ConnectionUsesTheExactSelectedDatabase()
    {
        const string catalog = "Finance;2026";
        var settings = new SqlConnectionStringBuilder(
            ConnectionStringBuilder.FromCredentials("sql.example", "admin", "password", catalog));

        Assert.Equal(catalog, settings.InitialCatalog);
    }

    [Theory]
    [InlineData(" ", "admin", "password", "master", "serverAddress")]
    [InlineData("sql.example", "", "password", "master", "username")]
    [InlineData("sql.example", "admin", "\t", "master", "password")]
    [InlineData("sql.example", "admin", "password", " ", "startupDatabase")]
    public void ConnectionRejectsBlankFields(string server, string user, string password, string catalog, string field)
    {
        Assert.Throws<ArgumentException>(field,
            () => ConnectionStringBuilder.FromCredentials(server, user, password, catalog));
    }

    [Fact]
    public void LoginAndUserCreationQuoteIdentifiersAndUnicodePasswords()
    {
        const string login = "François] O'Brien";
        Assert.Equal("CREATE LOGIN [François]] O'Brien] WITH PASSWORD = N'café''s #1'",
            SqlStatements.CreateLogin(login, "café's #1"));
        Assert.Equal("CREATE USER [François]] O'Brien] FOR LOGIN [François]] O'Brien]",
            SqlStatements.CreateUser(login));
    }

    [Fact]
    public async Task UnsupportedRolesAreRejectedBeforeConnecting()
    {
        var service = new DatabaseService();
        var offline = new CancellationToken(canceled: true);
        var grant = await service.AddRoleForUserAsync(
            "sql.example", "admin", "password", "db", "user", "sysadmin", offline);
        var revoke = await service.DeleteRoleForUserAsync(
            "sql.example", "admin", "password", "db", "user", "sysadmin", offline);

        Assert.False(grant.IsSuccessful);
        Assert.False(revoke.IsSuccessful);
    }

    [Fact]
    public async Task InvalidLoginDetailsAreRejectedBeforeConnecting()
    {
        var service = new DatabaseService();
        var offline = new CancellationToken(canceled: true);
        var longName = await service.AddLoginAsync(
            "sql.example", "admin", "password", new string('a', 129), "pass", offline);
        var invalidPassword = await service.AddLoginAsync(
            "sql.example", "admin", "password", "user", "pass\0word", offline);

        Assert.False(longName.IsSuccessful);
        Assert.False(invalidPassword.IsSuccessful);
    }
}

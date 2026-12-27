using Azuser.Client.Views.User;
using Azuser.Services.Model;
using Xunit;

namespace Azuser.Tests;

public sealed class RoleTests
{
    [Fact]
    public async Task CreateLoginValidatesConfirmationAndClearsBothPasswords()
    {
        var service = new FakeDatabaseService();
        var editor = new LoginDetailsViewModel(service, new("sql", "admin", "secret"), [], null)
        {
            Username = "Reports",
            Password = "password",
            ConfirmedPassword = "typo"
        };
        await editor.CreateAsync();
        Assert.Empty(service.Logins);
        Assert.True(editor.IsNew);
        Assert.NotNull(editor.Error);

        editor.ConfirmedPassword = editor.Password;
        await editor.CreateAsync();
        Assert.Equal("Reports", Assert.Single(service.Logins).Name);
        Assert.False(editor.IsNew);
        Assert.True(editor.CreatedLogin);
        Assert.Null(editor.Password);
        Assert.Null(editor.ConfirmedPassword);
        Assert.Null(editor.Error);
    }

    [Fact]
    public async Task ChangingDatabasesRetainsEditsAndOnlyRetriesUnsavedRoles()
    {
        var service = new FakeDatabaseService
        {
            Databases = [new("Sales"), new("Accounts")],
            Roles =
            {
                ["Sales"] = [new("db_owner", true), new("db_datareader"), new("db_datawriter")],
                ["Accounts"] = [new("db_datawriter")]
            },
            ChangeRole = (_, _, add) => new OperationResult(add, "Access denied")
        };
        var editor = new LoginDetailsViewModel(service, new("sql", "admin", "secret"), service.Databases, "Reports");
        editor.SelectedDatabase = editor.Databases[0];
        await editor.LoadRolesAsync();
        var roles = editor.SelectedDatabase.Roles!;
        roles[0].Value = false;
        roles[1].Value = true;
        editor.SelectedDatabase = editor.Databases[1];
        await editor.LoadRolesAsync();
        editor.SelectedDatabase.Roles![0].Value = true;
        editor.SelectedDatabase = editor.Databases[0];
        await editor.LoadRolesAsync();
        Assert.Same(roles, editor.SelectedDatabase.Roles);
        await editor.SaveAsync();
        Assert.Contains("Access denied", editor.Error);
        Assert.Equal([("Sales", "db_datareader", true), ("Sales", "db_owner", false)], service.RoleChanges);

        service.ChangeRole = null;
        await editor.SaveAsync();
        Assert.Null(editor.Error);
        Assert.Equal([("Sales", "db_owner", false), ("Accounts", "db_datawriter", true)], service.RoleChanges.Skip(2));
        await editor.SaveAsync();
        Assert.Equal(4, service.RoleChanges.Count);
    }
}

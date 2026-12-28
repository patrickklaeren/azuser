using Azuser.Client.DatabaseScopes;
using Azuser.Services;
using Azuser.Services.Model;

namespace Azuser.Client.Views.User;

public sealed class LoginDetailsViewModel(IDatabaseService service, ConnectionScope connection,
    IEnumerable<Database> databases, string? login) : BusyViewModel
{
    public string Username { get; set => Set(ref field, value ?? ""); } = login ?? "";
    public string? Password { get; set => Set(ref field, value); }
    public string? ConfirmedPassword { get; set => Set(ref field, value); }
    public bool IsNew { get; private set => Set(ref field, value); } = login is null;
    public bool CreatedLogin { get; private set; }
    public bool LoadFailed { get; private set => Set(ref field, value); }
    public List<DatabaseViewModel> Databases { get; } = databases.Select(db => new DatabaseViewModel(db.Name)).ToList();
    public DatabaseViewModel? SelectedDatabase { get; set => Set(ref field, value); }

    public Task CreateAsync() => RunAsync("Could not create the login.", async () =>
    {
        if (!IsNew)
            return;

        var user = Username.Trim();
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(Password))
        {
            Error = "Enter a username and password.";
            return;
        }
        if (Password != ConfirmedPassword)
        {
            Error = "The passwords do not match.";
            return;
        }

        var result = await service.AddLoginAsync(connection.ServerAddress, connection.Username,
            connection.Password, user, Password);
        if (!result.IsSuccessful)
        {
            Error = result.Message;
            return;
        }

        Username = user;
        Password = ConfirmedPassword = null;
        CreatedLogin = true;
        IsNew = false;
    });

    public async Task LoadRolesAsync()
    {
        LoadFailed = false;
        await RunAsync("Could not load roles.", async () =>
        {
            if (IsNew || SelectedDatabase is not { Roles: null } db)
                return;

            var roles = await service.GetRolesForUserInDatabaseAsync(connection.ServerAddress, connection.Username,
                connection.Password, db.Name, Username);
            db.Roles = roles.Select(role => new RoleViewModel(role)).ToList();
        });
        LoadFailed = Error is not null;
    }

    public Task SaveAsync() => RunAsync("Could not save roles.", async () =>
    {
        if (IsNew)
            return;

        foreach (var db in Databases)
        {
            if (db.Roles is null)
                continue;

            // A lost reply can hide a committed change. Read the memberships before sending it again.
            if (db.Roles.Any(role => role.IsUnconfirmed))
            {
                var current = await service.GetRolesForUserInDatabaseAsync(connection.ServerAddress,
                    connection.Username, connection.Password, db.Name, Username);
                foreach (var role in db.Roles.Where(role => role.IsUnconfirmed))
                    role.Reconcile(current.Any(r => r.RawSqlRoleName == role.RawSqlRoleName && r.Value));
            }

            // Removing the last role also removes the mapped user. Apply grants first when swapping roles.
            foreach (var role in db.Roles.Where(r => r.HasChanged).OrderByDescending(r => r.Value))
            {
                role.IsUnconfirmed = true;
                var result = role.Value
                    ? await service.AddRoleForUserAsync(connection.ServerAddress, connection.Username,
                        connection.Password, db.Name, Username, role.RawSqlRoleName)
                    : await service.DeleteRoleForUserAsync(connection.ServerAddress, connection.Username,
                        connection.Password, db.Name, Username, role.RawSqlRoleName);
                role.IsUnconfirmed = false;

                if (!result.IsSuccessful)
                {
                    Error = $"{db.Name} · {role.Name} — {result.Message}";
                    return;
                }

                role.AcceptChange();
            }
        }
    });
}

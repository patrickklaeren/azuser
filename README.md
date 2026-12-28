<h1 align="center">
  <img src=".resources/Icon.png" width="84" alt="" /><br />
  Azuser
</h1>

<p align="center">
  <strong>Manage Azure SQL Database and SQL Server logins without writing T-SQL.</strong><br />
  Free and open source for Windows, macOS and Linux.
</p>

<p align="center">
  <a href="https://github.com/patrickklaeren/azuser/releases">Downloads</a> ·
  <a href="#get-started">Get started</a> ·
  <a href="#how-azuser-manages-access">How it works</a> ·
  <a href="https://github.com/patrickklaeren/azuser/issues">Report an issue</a> ·
  <a href="LICENSE">MIT licence</a>
</p>

Azuser (pronounced *as-user*) is a desktop app for developers and database administrators who want to manage one SQL login across several databases from a single window.

Say your reporting service needs to read from both `Accounts` and `Sales`. Select the `reporting` login, choose **Edit roles**, tick **Data Reader** in each database and click **Save roles** once. Azuser creates the database users you need and applies your changes.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".resources/Roles-Dark.png" />
    <img src=".resources/Roles-Light.png" width="660" alt="Azuser role editor with Data Reader selected for the reporting login in the Sales database" />
  </picture>
</p>

## How Azuser manages access

A **login** signs in to the server. A **user** represents that login inside a database. A **role** gives the user a set of permissions. Azuser handles the link between them so you can concentrate on which roles each account needs.

- **Find a login.** Sort by name, default database, creation date or last change. See which logins are disabled and browse the databases visible to your account.
- **Set up a new account.** Choose **Add login** to create a login and go straight to the role editor. When you grant the first role, Azuser creates a matching database user if needed.
- **Review roles across databases.** Switch between databases without losing your edits. The editor shows nine fixed database roles, including Data Reader, Data Writer and Owner. Custom roles and direct grants are outside this view.
- **Retry a partial save.** Azuser commits each role change separately. If one fails, earlier changes stay in effect. Fix the problem and save again to apply the remaining edits. If the connection drops during a change, the next save first checks whether the server applied it.

> [!IMPORTANT]
> **Removing the last role also drops the database user**, including any permissions granted directly to that user. **Delete login** removes the server login after confirmation and leaves its database users in place. If you recreate a login with the same name, Azuser checks its identity before allowing changes to an existing user.

## Get started

Look for **Azuser v2.0** or later on [GitHub Releases](https://github.com/patrickklaeren/azuser/releases). Both download formats include .NET. Choose the `-single` archive for one executable, or the standard archive to keep the application files in a folder.

| Platform | Single executable | Launch after extracting |
| --- | --- | --- |
| Windows x64 | `Azuser-v2.0-win-x64-single.zip` | `Azuser.exe` |
| Linux x64 | `Azuser-v2.0-linux-x64-single.tar.gz` | `./Azuser` |
| macOS on Apple silicon | `Azuser-v2.0-osx-arm64-single.tar.gz` | `./Azuser` |
| macOS on Intel | `Azuser-v2.0-osx-x64-single.tar.gz` | `./Azuser` |

You can also [run Azuser from source](#build-and-contribute).

[Connect to your server](.resources/Connect.png) using SQL authentication. Your account needs access to `master` and permission to manage the relevant logins, users and roles. Azuser encrypts the connection and requires a trusted certificate that matches the server address.

**Remember server and username** saves those two fields in `Azuser/login.json` under your local application data directory. Azuser never saves your password. To clear the saved details, untick the option and connect successfully.

## Build and contribute

Azuser uses [Avalonia](https://avaloniaui.net/) and .NET 11. The [desktop client](src/Azuser.Client) handles the interface, and the [SQL service](src/Azuser.Services) talks to the server through Microsoft.Data.SqlClient.

Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and run these commands from the repository root.

```sh
dotnet build Azuser.slnx -c Release
dotnet test Azuser.slnx -c Release --no-build
dotnet run --project src/Azuser.Client -c Release --no-build
```

The [test suite](tests/Azuser.Tests) runs offline. You can exercise the desktop workflows without a SQL Server instance.

<details>
<summary>Publish a self-contained build</summary>

For Linux x64, run the following command.

```sh
dotnet publish src/Azuser.Client -c Release -r linux-x64 --self-contained -o artifacts/linux-x64
```

For other platforms, replace `linux-x64` in both places with `win-x64`, `osx-arm64` (Apple silicon) or `osx-x64` (Intel). Add `-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true` for a single executable. Launch `Azuser.exe` on Windows or `./Azuser` on macOS and Linux.

The [release workflow](.github/workflows/Release.yml) builds and tests all four targets on pull requests and pushes to `master`. A successful push to `master` uploads all eight archives as workflow artifacts. The first successful run for a new `Version` in [Directory.Build.props](Directory.Build.props) also tags the tested commit and publishes the archives on GitHub Releases. Later builds of the same version leave the published release unchanged.

</details>

Found a bug or have an idea for Azuser? [Open an issue](https://github.com/patrickklaeren/azuser/issues/new) or send a pull request.

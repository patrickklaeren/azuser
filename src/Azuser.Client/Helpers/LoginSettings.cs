using System.Text.Json;

namespace Azuser.Client.Helpers;

public sealed record RememberedLogin(string ServerAddress, string Username);

public sealed class LoginSettings(string directory)
{
    private readonly string _path = Path.Combine(directory, "Azuser", "login.json");

    public RememberedLogin? Load()
    {
        try
        {
            return JsonSerializer.Deserialize<RememberedLogin>(File.ReadAllText(_path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Save(RememberedLogin? login)
    {
        if (login is null)
        {
            File.Delete(_path);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(login));
    }
}

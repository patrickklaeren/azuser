using Azuser.Services.Model;

namespace Azuser.Client.Views.User;

public sealed class RoleViewModel(DatabaseRole role)
{
    private bool _savedValue = role.Value;
    public string RawSqlRoleName => role.RawSqlRoleName;
    public string Name => role.Name;
    public bool Value { get; set; } = role.Value;
    public bool HasChanged => Value != _savedValue;

    /// <summary>A change was sent, but no reply says whether the server applied it.</summary>
    public bool IsUnconfirmed { get; set; }

    public void AcceptChange() => _savedValue = Value;

    public void Reconcile(bool serverValue)
    {
        _savedValue = serverValue;
        IsUnconfirmed = false;
    }
}

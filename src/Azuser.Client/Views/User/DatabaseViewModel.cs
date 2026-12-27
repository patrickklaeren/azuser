namespace Azuser.Client.Views.User;

public sealed class DatabaseViewModel(string name) : ViewModelBase
{
    public string Name { get; } = name;
    public List<RoleViewModel>? Roles { get; set => Set(ref field, value); }
}

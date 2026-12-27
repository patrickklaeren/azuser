namespace Azuser.Services.Model
{
    public sealed class Database
    {
        public Database(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }
}

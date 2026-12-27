namespace Azuser.Services.Model
{
    public sealed class ConnectionResult
    {
        public ConnectionResult(bool isSuccessful, string message = "")
        {
            IsSuccessful = isSuccessful;
            Message = message;
        }

        public bool IsSuccessful { get; }
        public string Message { get; }
    }
}

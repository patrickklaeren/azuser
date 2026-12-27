namespace Azuser.Services.Model
{
    public sealed class OperationResult
    {
        public OperationResult(bool successful, string message = "")
        {
            IsSuccessful = successful;
            Message = message;
        }

        public bool IsSuccessful { get; }
        public string Message { get; }
    }
}

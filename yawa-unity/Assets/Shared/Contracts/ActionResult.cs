namespace Yawa.Shared.Contracts
{
    /// <summary>Beklenen iş hataları istisna değil, oyuncuya gösterilebilir mesaj taşır.</summary>
    public sealed class ActionResult
    {
        private ActionResult(bool isSuccess, string message)
        {
            IsSuccess = isSuccess;
            Message = message;
        }

        public bool IsSuccess { get; }

        public string Message { get; }

        public static ActionResult Success(string message) => new ActionResult(true, message);

        public static ActionResult Failure(string message) => new ActionResult(false, message);
    }
}

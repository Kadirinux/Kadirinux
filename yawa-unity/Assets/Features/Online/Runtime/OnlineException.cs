using System;

namespace Yawa.Online
{
    public enum OnlineProblem
    {
        /// <summary>Sunucuya ulaşılamadı; bağlantı gelince aynı iş yeniden denenebilir.</summary>
        Offline,

        /// <summary>Hesabın oturumu geçersiz; bu telefondan geri dönülemez.</summary>
        SessionLost,

        /// <summary>Sunucu beklenmeyen bir yanıt verdi.</summary>
        ServerError,
    }

    public sealed class OnlineException : Exception
    {
        public OnlineException(OnlineProblem problem, string message, Exception? innerException = null)
            : base(message, innerException)
        {
            Problem = problem;
        }

        public OnlineProblem Problem { get; }
    }
}

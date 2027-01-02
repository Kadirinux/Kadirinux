#nullable enable
using System;

namespace Yawa.Economy
{
    /// <summary>
    /// Para hesaplarının tek yuvarlama noktası. Kuruş yoktur: ekranda görünen tutar gerçek tutarın aynısıdır.
    /// </summary>
    public static class Money
    {
        private const int DECIMAL_PLACES = 0;

        public static decimal Round(decimal amount) =>
            Math.Round(amount, DECIMAL_PLACES, MidpointRounding.AwayFromZero);
    }
}

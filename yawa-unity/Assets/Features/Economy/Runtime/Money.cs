#nullable enable
using System;

namespace Yawa.Economy
{
    /// <summary>Para hesaplarının tek yuvarlama noktası. Bütün tutarlar iki ondalıklıdır.</summary>
    public static class Money
    {
        private const int DECIMAL_PLACES = 2;

        public static decimal Round(decimal amount) =>
            Math.Round(amount, DECIMAL_PLACES, MidpointRounding.AwayFromZero);
    }
}

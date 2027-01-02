using System;

namespace Yawa.Shared.Contracts
{
    /// <summary>Satış penceresinin hazır yazdığı fiyat. Unity ve önizlemeler aynı öneriyi gösterir.</summary>
    public static class PriceAdvice
    {
        // Toptan alınan mal piyasa fiyatına satılınca kâr bırakır. Fiyat alıştan sonra düştüyse öneri
        // maliyeti ve ilan ücretini karşılayacak kadar yükselir.
        private const decimal LEAST_GAIN = 1.12m;

        // Müşterinin almayacağı fiyat, kârlı görünse de iyi öneri değildir.
        private const decimal MAX_MARKUP = 1.18m;

        public static decimal Suggest(decimal marketPrice, decimal averageCost) =>
            Math.Round(Math.Min(marketPrice * MAX_MARKUP, Math.Max(marketPrice, averageCost * LEAST_GAIN)), MidpointRounding.AwayFromZero);
    }
}

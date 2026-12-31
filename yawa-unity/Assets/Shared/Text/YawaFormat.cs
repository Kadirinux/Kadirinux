using System;
using System.Globalization;

namespace Yawa.Shared.Text
{
    /// <summary>Para, yüzde ve süre biçimleri tek yerde. Cihaz dilinden bağımsızdır.</summary>
    public static class YawaFormat
    {
        public const string CurrencyName = "Yawa";

        private const decimal MaxPrice = 1_000_000_000m;

        private static readonly NumberFormatInfo Numbers = new NumberFormatInfo
        {
            NumberGroupSeparator = ".",
            NumberDecimalSeparator = ",",
            NumberGroupSizes = new[] { 3 },
        };

        public static string Amount(decimal value) => value.ToString("#,0.##", Numbers);

        public static string Money(decimal value) => $"{Amount(value)} {CurrencyName}";

        public static string SignedPercent(decimal ratio)
        {
            decimal percent = Math.Round(ratio * 100m, 1, MidpointRounding.AwayFromZero);
            string sign = percent > 0m ? "+" : string.Empty;
            return $"{sign}{percent.ToString("0.#", Numbers)}%";
        }

        public static string Countdown(TimeSpan remaining)
        {
            if (remaining <= TimeSpan.Zero)
            {
                return "Sezon bitti";
            }

            return remaining.Days > 0
                ? $"{remaining.Days} gün {remaining.Hours} saat"
                : $"{remaining.Hours} saat";
        }

        /// <summary>Oyun gününün gerçek gün sanılmaması için birimi hep yazar.</summary>
        public static string GameCountdown(TimeSpan remaining)
        {
            if (remaining <= TimeSpan.Zero)
            {
                return "Sezon bitti";
            }

            return remaining.TotalDays >= 1d
                ? $"{(int)remaining.TotalDays} oyun günü"
                : $"{Math.Max(1, (int)remaining.TotalHours)} oyun saati";
        }

        /// <summary>
        /// Oyuncunun yazdığı fiyatı okur. Virgül ondalık ayırıcıdır; nokta yalnızca doğru
        /// yerdeyse binlik sayılır, çünkü "12.5" sessizce 125 olursa oyuncu para kaybeder.
        /// </summary>
        public static bool TryParsePrice(string? input, out decimal price)
        {
            price = 0m;
            string text = (input ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return false;
            }

            string[] parts = text.Split(',');
            if (parts.Length > 2 || (parts.Length == 2 && (parts[1].Length == 0 || parts[1].Length > 2)))
            {
                return false;
            }

            string[] groups = parts[0].Split('.');
            for (int index = 0; index < groups.Length; index++)
            {
                bool isGroupValid = index == 0
                    ? groups[0].Length > 0 && (groups.Length == 1 || groups[0].Length <= 3)
                    : groups[index].Length == 3;
                if (!isGroupValid)
                {
                    return false;
                }
            }

            string normalized = string.Concat(groups) + (parts.Length == 2 ? "." + parts[1] : string.Empty);
            bool isParsed = decimal.TryParse(
                normalized,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal parsed);
            if (!isParsed || parsed <= 0m || parsed > MaxPrice)
            {
                return false;
            }

            price = parsed;
            return true;
        }
    }
}

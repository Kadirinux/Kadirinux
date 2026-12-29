using System;
using System.Collections.Generic;
using System.Globalization;

namespace Yawa.Shared.Theme
{
    /// <summary>
    /// Renklerin tek kaynağı. YawaTheme.uss aynı değerleri değişken olarak tutar;
    /// ikisinin aynı kaldığını ThemeTests denetler.
    /// </summary>
    public static class Palette
    {
        public const string Canvas = "#FAF6EC";
        public const string Surface = "#FFFFFF";
        public const string Sunken = "#F0EFEA";
        public const string Border = "#E2DFD7";
        public const string Ink = "#3C3C3C";
        public const string InkStrong = "#2B2620";
        public const string InkMuted = "#6B665C";
        public const string Green = "#58CC02";
        public const string GreenLip = "#46A302";
        public const string Blue = "#2F6FDE";
        public const string BlueLip = "#2257B5";
        public const string Gold = "#FFC800";
        public const string GoldLip = "#E5A400";
        public const string Orange = "#FF9600";
        public const string OrangeLip = "#E07B00";
        public const string Red = "#FF4B4B";
        public const string RedLip = "#EA2B2B";
        public const string Purple = "#CE82FF";
        public const string PurpleLip = "#A560E8";
        public const string GainText = "#2E7300";
        public const string LossText = "#C41E1E";

        /// <summary>USS değişken adı → değer.</summary>
        public static IReadOnlyDictionary<string, string> UssVariables { get; } = new Dictionary<string, string>
        {
            ["--yawa-canvas"] = Canvas,
            ["--yawa-surface"] = Surface,
            ["--yawa-sunken"] = Sunken,
            ["--yawa-border"] = Border,
            ["--yawa-ink"] = Ink,
            ["--yawa-ink-strong"] = InkStrong,
            ["--yawa-ink-muted"] = InkMuted,
            ["--yawa-green"] = Green,
            ["--yawa-green-lip"] = GreenLip,
            ["--yawa-blue"] = Blue,
            ["--yawa-blue-lip"] = BlueLip,
            ["--yawa-gold"] = Gold,
            ["--yawa-gold-lip"] = GoldLip,
            ["--yawa-orange"] = Orange,
            ["--yawa-orange-lip"] = OrangeLip,
            ["--yawa-red"] = Red,
            ["--yawa-red-lip"] = RedLip,
            ["--yawa-purple"] = Purple,
            ["--yawa-purple-lip"] = PurpleLip,
            ["--yawa-gain-text"] = GainText,
            ["--yawa-loss-text"] = LossText,
        };

        /// <summary>WCAG 2 kontrast oranı (1 ile 21 arası).</summary>
        public static double GetContrast(string firstHex, string secondHex)
        {
            double first = GetLuminance(firstHex);
            double second = GetLuminance(secondHex);
            return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
        }

        private static double GetLuminance(string hex) =>
            (0.2126 * GetLinearChannel(hex, 1)) + (0.7152 * GetLinearChannel(hex, 3)) + (0.0722 * GetLinearChannel(hex, 5));

        private static double GetLinearChannel(string hex, int start)
        {
            int raw = int.Parse(hex.Substring(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            double channel = raw / 255d;
            return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
    }
}

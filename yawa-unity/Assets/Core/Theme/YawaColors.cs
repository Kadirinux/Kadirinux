using UnityEngine;
using Yawa.Shared.Theme;

namespace Yawa.Core.Theme
{
    /// <summary>Kodla çizilen öğeler için palet renkleri. Değerler Palette'ten gelir.</summary>
    public static class YawaColors
    {
        public static readonly Color Canvas = Parse(Palette.Canvas);
        public static readonly Color Surface = Parse(Palette.Surface);
        public static readonly Color Sunken = Parse(Palette.Sunken);
        public static readonly Color Border = Parse(Palette.Border);
        public static readonly Color Ink = Parse(Palette.Ink);
        public static readonly Color InkMuted = Parse(Palette.InkMuted);
        public static readonly Color Green = Parse(Palette.Green);
        public static readonly Color GreenLip = Parse(Palette.GreenLip);
        public static readonly Color Blue = Parse(Palette.Blue);
        public static readonly Color BlueLip = Parse(Palette.BlueLip);
        public static readonly Color Gold = Parse(Palette.Gold);
        public static readonly Color GoldLip = Parse(Palette.GoldLip);
        public static readonly Color Orange = Parse(Palette.Orange);
        public static readonly Color OrangeLip = Parse(Palette.OrangeLip);
        public static readonly Color Red = Parse(Palette.Red);
        public static readonly Color RedLip = Parse(Palette.RedLip);
        public static readonly Color Purple = Parse(Palette.Purple);
        public static readonly Color PurpleLip = Parse(Palette.PurpleLip);

        public static Color Parse(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                return color;
            }

            Debug.LogError($"Geçersiz palet rengi: {hex}");
            return Color.magenta;
        }
    }
}

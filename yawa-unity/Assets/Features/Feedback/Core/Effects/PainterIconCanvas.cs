using System.Collections.Generic;
using System.Globalization;
using Yawa.Companions.Core;
using Yawa.Shared.Art;

namespace Yawa.Feedback.Core
{
    /// <summary>Ürün çizimlerini efektlerin ağına boyar; depodaki resimle uçan resim aynı çizimdir.</summary>
    internal sealed class PainterIconCanvas : IIconCanvas
    {
        private static readonly Dictionary<string, Ink> Inks = new Dictionary<string, Ink>();

        private Painter painter = new Painter();

        public PainterIconCanvas On(Painter target)
        {
            painter = target;
            return this;
        }

        public void Circle(string hexColor, float centerX, float centerY, float radius) =>
            painter.Ellipse(centerX, centerY, radius, radius).Fill(GetInk(hexColor));

        public void RoundRect(string hexColor, float x, float y, float width, float height, float radius) =>
            painter.RoundRect(x, y, width, height, radius).Fill(GetInk(hexColor));

        public void Polygon(string hexColor, params float[] points)
        {
            painter.Begin();
            for (int index = 0; index + 1 < points.Length; index += 2)
            {
                painter.To(points[index], points[index + 1]);
            }

            painter.Fill(GetInk(hexColor));
        }

        /// <summary>"#RRGGBB" → renk. Efekt her karede çizildiği için sonuç saklanır.</summary>
        public static Ink GetInk(string hexColor)
        {
            if (!Inks.TryGetValue(hexColor, out Ink ink))
            {
                ink = Ink.Hex(uint.Parse(hexColor.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                Inks.Add(hexColor, ink);
            }

            return ink;
        }
    }
}

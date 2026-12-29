using System;

namespace Yawa.Companions.Core
{
    public enum BubbleStyle { Speech, Shout }

    /// <summary>
    /// Balonun kâğıt gövdesini, kuyruğunu, isim etiketini ve "devam" okunu çizer. Ölçüler dp cinsindendir.
    /// Yazılar burada değildir; onları görünüm katmanı üstüne koyar.
    /// </summary>
    public static class BubbleArtist
    {
        public const float LipHeight = 5f;
        public const float NamePlateHeight = 26f;
        private const float OutlineWidth = 2.6f;
        private const float CornerRadius = 18f;
        private const float TailHalfWidth = 11f;

        private static readonly Ink Paper = Ink.Hex(0xFFFCF5);
        private static readonly Ink PaperLip = Ink.Hex(0xE3D2B4);
        private static readonly Ink Line = Ink.Hex(0x3A2430);
        private static readonly Ink ShoutPaper = Ink.Hex(0xFFE9A8);
        private static readonly Ink ShoutLip = Ink.Hex(0xE5A400);

        /// <param name="tip">Kuyruğun ucu; balonun sol üst köşesine göre.</param>
        public static void Draw(Painter p, float width, float height, Point tip, BubbleStyle style, CharacterDefinition speaker,
            float nameWidth, bool showNext, float time)
        {
            if (width < CornerRadius * 2f || height < CornerRadius * 2f) return;
            bool shout = style == BubbleStyle.Shout;
            // Koyu taban balonla aynı biçimde, LipHeight kadar aşağıda durur.
            Outline(p, width, height, LipHeight, tip, shout, time);
            p.Fill(shout ? ShoutLip : PaperLip).Stroke(Line, OutlineWidth, -1f, true);
            Outline(p, width, height, 0f, tip, shout, time);
            p.Fill(shout ? ShoutPaper : Paper).Stroke(Line, OutlineWidth, -1f, true);
            DrawNamePlate(p, speaker, nameWidth);
            if (showNext) DrawNext(p, width, height, speaker, time);
        }

        private static void Outline(Painter p, float width, float height, float drop, Point tip, bool shout, float time)
        {
            const int CornerSteps = 6;
            bool below = tip.Y > height, above = tip.Y < 0f, left = tip.X < 0f;
            // Kuyruk hangi kenardan çıkıyorsa o kenarın üstünde, köşelerden uzak bir kök seçilir.
            float rootX = Maths.Clamp(tip.X, CornerRadius + TailHalfWidth + 4f, width - CornerRadius - TailHalfWidth - 4f);
            float rootY = Maths.Clamp(tip.Y, CornerRadius + TailHalfWidth, height - CornerRadius - TailHalfWidth);
            p.Begin();
            Corner(p, width - CornerRadius, height - CornerRadius + drop, 0, CornerSteps);
            if (below) Tail(p, new Point(rootX, height + drop), new Point(1f, 0f), tip);
            else if (shout) Teeth(p, new Point(width - CornerRadius, height + drop), new Point(CornerRadius, height + drop), new Point(0f, 1f), time);
            Corner(p, CornerRadius, height - CornerRadius + drop, 1, CornerSteps);
            if (!below && !above && left) Tail(p, new Point(0f, rootY + drop), new Point(0f, 1f), tip);
            Corner(p, CornerRadius, CornerRadius + drop, 2, CornerSteps);
            if (above) Tail(p, new Point(rootX, drop), new Point(-1f, 0f), tip);
            else if (shout) Teeth(p, new Point(CornerRadius, drop), new Point(width - CornerRadius, drop), new Point(0f, -1f), time);
            Corner(p, width - CornerRadius, CornerRadius + drop, 3, CornerSteps);
            if (!below && !above && !left) Tail(p, new Point(width, rootY + drop), new Point(0f, -1f), tip);
        }

        private static void Corner(Painter p, float x, float y, int quarter, int steps)
        {
            for (int i = 0; i <= steps; i++)
            {
                float angle = (quarter + i / (float)steps) * Maths.Tau / 4f;
                p.To(x + Maths.Cos(angle) * CornerRadius, y + Maths.Sin(angle) * CornerRadius);
            }
        }

        /// <summary>Kökten uca hafif kıvrılan boynuz biçimli kuyruk. side, çizim yönünün tersine bakan kenar yönüdür.</summary>
        private static void Tail(Painter p, Point root, Point side, Point tip)
        {
            const int Steps = 7;
            Point start = root + side * TailHalfWidth, end = root - side * TailHalfWidth;
            Point bend = Point.Lerp(root, tip, 0.55f) - side * 5f;
            for (int i = 0; i <= Steps; i++) p.To(Quadratic(start, bend + side * 5f, tip, i / (float)Steps));
            for (int i = 1; i <= Steps; i++) p.To(Quadratic(tip, bend - side * 1f, end, i / (float)Steps));
        }

        private static Point Quadratic(Point a, Point b, Point c, float t) =>
            Point.Lerp(Point.Lerp(a, b, t), Point.Lerp(b, c, t), t);

        /// <summary>Bağıran balonun tırtıklı kenarı; hafifçe kıpırdar.</summary>
        private static void Teeth(Painter p, Point from, Point to, Point outward, float time)
        {
            float length = (to - from).Length;
            int count = Math.Max(4, (int)(length / 19f));
            for (int i = 1; i < count * 2; i++)
            {
                float height = i % 2 == 0 ? 0f : 5f + Maths.Sin(time * 9f + i * 1.7f) * 1.1f;
                p.To(Point.Lerp(from, to, i / (float)(count * 2)) + outward * height);
            }
        }

        private static void DrawNamePlate(Painter p, CharacterDefinition speaker, float nameWidth)
        {
            if (nameWidth <= 0f) return;
            const float Left = 14f, Top = -NamePlateHeight * 0.58f;
            p.Push().TurnAt(Left, Top, -0.025f);
            p.RoundRect(Left, Top + 3f, nameWidth, NamePlateHeight, 8f).Fill(speaker.AccentLip).Stroke(Line, OutlineWidth, -1f, true);
            p.RoundRect(Left, Top, nameWidth, NamePlateHeight, 8f).Fill(speaker.Accent).Stroke(Line, OutlineWidth, -1f, true);
            p.Pop();
        }

        private static void DrawNext(Painter p, float width, float height, CharacterDefinition speaker, float time)
        {
            float hop = Math.Abs(Maths.Sin(time * 4.2f)) * 4f;
            p.Push().Move(width - 23f, height - 15f - hop);
            p.Begin().To(-7f, -4f).To(7f, -4f).To(0f, 5f).Stroke(Line, 5f, -1f, true).Fill(speaker.Accent);
            p.Pop();
        }
    }
}

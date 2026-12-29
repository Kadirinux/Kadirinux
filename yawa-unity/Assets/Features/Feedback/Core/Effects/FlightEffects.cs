using System;
using System.Collections.Generic;
using Yawa.Companions.Core;

namespace Yawa.Feedback.Core
{
    /// <summary>Ürün yay çizerek hedefe uçar, hızına göre uzar, varınca küçülür.</summary>
    internal sealed class ProductFlight : StageEffect
    {
        private const float StartSize = 60f;
        private const float EndSize = 26f;

        private readonly string iconKey;
        private readonly Point from;
        private readonly Point to;
        private readonly Point control;

        public ProductFlight(string iconKey, Point from, Point to, float duration)
            : base(duration)
        {
            this.iconKey = iconKey;
            this.from = from;
            this.to = to;

            // Yay, iki uçtan yüksek bir noktadan geçer; hedef aşağıda olsa da ürün önce havalanır.
            control = new Point(from.X + ((to.X - from.X) * 0.45f), Math.Min(from.Y, to.Y) - 90f);
        }

        public override void Draw(Painter painter, float time)
        {
            float t = Ease.InOutCubic(time / Duration);
            Point position = Curves.Arc(from, control, to, t);
            float speed = 4f * t * (1f - t);
            float size = Maths.Lerp(StartSize, EndSize, t) * Maths.Lerp(0.92f, 1f, Ease.OutQuad(time / 0.08f));
            float lean = Math.Sign(to.X - from.X) * speed * 0.35f;
            Props.Product(painter, iconKey, position.X, position.Y, size, lean, 1f + (speed * 0.14f));
        }
    }

    internal static class Curves
    {
        public static Point Arc(Point from, Point control, Point to, float t) =>
            Point.Lerp(Point.Lerp(from, control, t), Point.Lerp(control, to, t), t);
    }

    /// <summary>Sırayla kalkan paralar. Her biri biraz ayrı bir yoldan gider, döner.</summary>
    internal sealed class CoinStream : StageEffect
    {
        private const float Radius = 10f;
        private const float Spread = 46f;

        private readonly Point from;
        private readonly Point to;
        private readonly int count;
        private readonly float gap;
        private readonly float flightTime;

        public CoinStream(Point from, Point to, int count, float gap, float flightTime)
            : base(((count - 1) * gap) + flightTime)
        {
            this.from = from;
            this.to = to;
            this.count = count;
            this.gap = gap;
            this.flightTime = flightTime;
        }

        public override void Draw(Painter painter, float time)
        {
            for (int coin = 0; coin < count; coin++)
            {
                float raw = Ease.Span(time, coin * gap, flightTime);
                if (raw <= 0f || raw >= 1f)
                {
                    continue;
                }

                // Kalkışta kısa bir sıçrama, sonra hedefe hızlanma: para "çekiliyormuş" gibi durur.
                float t = Maths.Lerp(Ease.InCubic(raw), Ease.InOutCubic(raw), 0.5f);
                float side = (Maths.Hash(coin, 11) * 2f) - 1f;
                var control = new Point(
                    ((from.X + to.X) * 0.5f) + (side * Spread * 2f),
                    from.Y + ((to.Y - from.Y) * 0.3f) - (Maths.Hash(coin, 12) * Spread));
                Point position = Curves.Arc(from, control, to, t);
                float pop = Maths.OutBack(raw / 0.18f);
                float size = Radius * Maths.Lerp(1.15f, 0.8f, t) * pop;
                if (size > 0.5f)
                {
                    Props.Coin(painter, position.X, position.Y, size, (time * 11f) + coin);
                }
            }
        }
    }

    /// <summary>Kesenin yanında beliren tutar. Kazanç yükselir, kayıp düşer; işaret renkten bağımsız okunur.</summary>
    internal sealed class FloatingAmount : StageEffect
    {
        private const float TextSize = 20f;
        private const float DigitWidth = 11.5f;

        private readonly string text;
        private readonly Point position;
        private readonly float travel;
        private readonly TextTone tone;
        private readonly bool isStill;

        /// <param name="travel">Eksi yukarı, artı aşağı.</param>
        /// <param name="isStill">Hareket azaltılmışsa yazı yalnızca belirip söner.</param>
        public FloatingAmount(string text, Point position, float travel, TextTone tone, float duration, bool isStill)
            : base(duration)
        {
            this.text = text;
            this.position = position;
            this.travel = travel;
            this.tone = tone;
            this.isStill = isStill;
        }

        public override void Draw(Painter painter, float time)
        {
            float opacity = GetOpacity(time);
            float width = (text.Length * DigitWidth) + 26f;
            Point at = GetPosition(time);
            float scale = GetScale(time);
            painter.Push().Move(at.X, at.Y).Scale(scale, scale);
            painter.RoundRect(-width / 2f, -14f, width, 34f, 12f).Fill(Props.PaperLip.Fade(opacity)).Stroke(Props.Outline.Fade(opacity), 2.4f, -1f, true);
            painter.RoundRect(-width / 2f, -18f, width, 34f, 12f).Fill(Props.Paper.Fade(opacity)).Stroke(Props.Outline.Fade(opacity), 2.4f, -1f, true);
            painter.Pop();
        }

        public override void CollectTexts(List<TextSprite> texts, float time)
        {
            Point at = GetPosition(time);
            texts.Add(new TextSprite(text, at.X, at.Y - 1f, TextSize, tone, GetOpacity(time), GetScale(time)));
        }

        private Point GetPosition(float time) =>
            isStill ? position : new Point(position.X, position.Y + (travel * Ease.OutCubic(time / (Duration * 0.7f))));

        private float GetScale(float time) => isStill ? 1f : Maths.Lerp(0.9f, 1f, Maths.OutBack(time / 0.18f));

        private float GetOpacity(float time) => Math.Min(Ease.Span(time, 0f, 0.09f), 1f - Ease.Span(time, Duration - 0.16f, 0.16f));
    }

    internal sealed class LandingBurst : StageEffect
    {
        private readonly Point at;
        private readonly float radius;
        private readonly Ink ink;

        public LandingBurst(Point at, float radius, Ink ink)
            : base(0.32f)
        {
            this.at = at;
            this.radius = radius;
            this.ink = ink;
        }

        public override void Draw(Painter painter, float time) => Props.Burst(painter, at.X, at.Y, radius, time / Duration, ink);
    }

    /// <summary>Komşuların getirdiği ürünler yukarıdan düşer, sekip depoya girer.</summary>
    internal sealed class FallingGoods : StageEffect
    {
        private const float Gap = 0.12f;
        private const float DropTime = 0.55f;

        private readonly string[] iconKeys;
        private readonly Point to;

        public FallingGoods(string[] iconKeys, Point to)
            : base(((iconKeys.Length - 1) * Gap) + DropTime)
        {
            this.iconKeys = iconKeys;
            this.to = to;
        }

        public override void Draw(Painter painter, float time)
        {
            for (int item = 0; item < iconKeys.Length; item++)
            {
                float t = Ease.Span(time, item * Gap, DropTime);
                if (t <= 0f || t >= 1f)
                {
                    continue;
                }

                float side = (Maths.Hash(item, 5) * 2f) - 1f;
                float x = to.X + (side * 60f * (1f - t));
                float y = to.Y - (300f * (1f - Ease.InQuad(t)));
                Props.Product(painter, iconKeys[item], x, y, Maths.Lerp(44f, 30f, t), side * (1f - t) * 1.6f, 1f + (t * 0.12f));
            }
        }
    }
}

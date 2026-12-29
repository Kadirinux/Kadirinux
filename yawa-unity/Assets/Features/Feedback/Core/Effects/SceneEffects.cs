using System;
using System.Collections.Generic;
using Yawa.Companions.Core;

namespace Yawa.Feedback.Core
{
    /// <summary>Ürüne etiket bağlanır, damga iner, etiket tezgâha uçar.</summary>
    internal sealed class ListingTag : StageEffect
    {
        public const float StampTime = 0.33f;
        private const float StampDrop = 0.09f;
        private const float LeaveTime = 0.66f;
        private const float LeaveDuration = 0.28f;

        private readonly string iconKey;
        private readonly Point center;
        private readonly Point shop;

        public ListingTag(string iconKey, Point center, Point shop)
            : base(LeaveTime + LeaveDuration)
        {
            this.iconKey = iconKey;
            this.center = center;
            this.shop = shop;
        }

        public override void Draw(Painter painter, float time)
        {
            GetPlacement(time, out Point at, out float scale, out float turn);
            Props.PriceTag(painter, at.X, at.Y, 128f, 144f, turn, scale, Props.Gold, Props.GoldLip);
            painter.Push().Move(at.X, at.Y).Turn(turn).Scale(scale, scale);
            painter.RoundRect(-48f, -42f, 96f, 74f, 10f).Fill(Props.Paper);
            Props.Product(painter, iconKey, 0f, -5f, 62f);
            float drop = Ease.Span(time, StampTime - StampDrop, StampDrop);
            if (drop > 0f)
            {
                float stampScale = Maths.Lerp(1.9f, 1f, Ease.InQuad(drop));
                painter.Move(0f, 48f).Turn(-0.1f).Scale(stampScale, stampScale);
                painter.RoundRect(-50f, -14f, 100f, 28f, 7f).Fill(Props.Paper.Fade(drop)).Stroke(Props.RedLip.Fade(drop), 3.4f, -1f, true);
            }

            painter.Pop();
        }

        public override void CollectTexts(List<TextSprite> texts, float time)
        {
            float drop = Ease.Span(time, StampTime - StampDrop, StampDrop);
            if (drop <= 0f)
            {
                return;
            }

            GetPlacement(time, out Point at, out float scale, out float turn);
            float x = -Maths.Sin(turn) * 48f * scale, y = Maths.Cos(turn) * 48f * scale;
            texts.Add(new TextSprite(
                "SATILIK", at.X + x, at.Y + y, 17f, TextTone.Stamp, drop, scale * Maths.Lerp(1.9f, 1f, Ease.InQuad(drop)), (turn - 0.1f) * 360f / Maths.Tau));
        }

        private void GetPlacement(float time, out Point at, out float scale, out float turn)
        {
            float leave = Ease.InCubic(Ease.Span(time, LeaveTime, LeaveDuration));
            var control = new Point(shop.X + ((center.X - shop.X) * 0.4f), center.Y - 50f);
            at = Curves.Arc(center, control, shop, leave);
            float thump = Ease.Punch(Ease.Span(time, StampTime, 0.2f));
            scale = Maths.Lerp(0.8f, 1f, Maths.OutBack(time / 0.2f)) * (1f - (0.06f * thump)) * Maths.Lerp(1f, 0.16f, leave);

            // Etiket ipten sarkıyormuş gibi salınarak durur.
            turn = (Ease.Wobble(time / 0.6f, 1.5f) * 0.22f) - (leave * 0.3f);
        }
    }

    /// <summary>Onay işareti düğmenin köşesinde çizilir.</summary>
    internal sealed class FollowCheck : StageEffect
    {
        private readonly Point at;

        public FollowCheck(Point at)
            : base(0.75f)
        {
            this.at = at;
        }

        public override void Draw(Painter painter, float time)
        {
            float scale = Maths.Lerp(0.6f, 1f, Maths.OutBack(time / 0.2f)) * (1f - (Ease.InCubic(Ease.Span(time, 0.6f, 0.15f)) * 0.6f));
            float opacity = 1f - Ease.Span(time, 0.62f, 0.13f);
            float rise = 18f * Ease.OutCubic(time / 0.3f);
            painter.Push().Move(at.X, at.Y - 22f - rise).Scale(scale, scale);
            painter.Ellipse(0f, 4f, 20f, 20f).Fill(Props.BlueLip.Fade(opacity)).Stroke(Props.Outline.Fade(opacity), 2.6f, -1f, true);
            painter.Ellipse(0f, 0f, 20f, 20f).Fill(Props.Blue.Fade(opacity)).Stroke(Props.Outline.Fade(opacity), 2.6f, -1f, true);

            // Önce kısa, sonra uzun kol çizilir; kalem hareketi gibi okunur.
            float pen = Ease.OutCubic(Ease.Span(time, 0.1f, 0.2f)) * 3f;
            if (pen > 0f)
            {
                painter.Begin().To(-8f, 1f);
                float first = Math.Min(pen, 1f), second = Maths.Clamp((pen - 1f) / 2f);
                painter.To(-8f + (6f * first), 1f + (6f * first));
                if (second > 0f)
                {
                    painter.To(-2f + (11f * second), 7f - (13f * second));
                }

                painter.Stroke(Props.White.Fade(opacity), 5f);
            }

            painter.Pop();
        }
    }

    /// <summary>Yeni takipçi sağdan yürür, durup el sallar, zıplayıp takipçi sayacına girer.</summary>
    internal sealed class VisitorWalk : StageEffect
    {
        public const float ArriveTime = 1.35f;
        private const float WalkTime = 0.62f;
        private const float WaveTime = 0.34f;
        private const float StepsPerSecond = 6.5f;
        private const float LaneOffset = 100f;

        private readonly Point counter;
        private readonly float screenWidth;
        private readonly int seed;

        public VisitorWalk(Point counter, float screenWidth, string name)
            : base(ArriveTime)
        {
            this.counter = counter;
            this.screenWidth = screenWidth;
            seed = GetSeed(name);
        }

        public override void Draw(Painter painter, float time)
        {
            float standX = Math.Min(counter.X, screenWidth - 40f) - 30f;
            float ground = counter.Y + LaneOffset;
            float walk = Ease.OutQuad(time / WalkTime);
            float leap = Ease.Span(time, WalkTime + WaveTime, ArriveTime - WalkTime - WaveTime);
            float step = time < WalkTime ? time * StepsPerSecond : (WalkTime * StepsPerSecond) + ((time - WalkTime) * 5f);
            var stand = new Point(Maths.Lerp(screenWidth + 40f, standX, walk), ground);
            if (leap <= 0f)
            {
                Props.Townsperson(painter, stand.X, stand.Y, 1.15f, seed, step);
                return;
            }

            // Sıçramadan önce kısa bir çömelme hareketi haber verir.
            float t = Ease.InCubic(leap);
            Point at = Curves.Arc(stand, new Point(standX - 6f, counter.Y - 40f), new Point(counter.X, counter.Y + 10f), t);
            Props.Townsperson(painter, at.X, at.Y, Maths.Lerp(1.15f, 0.25f, t), seed, step);
        }

        // string.GetHashCode her çalıştırmada değişebilir; kişi hep aynı görünsün diye kendi toplamı kullanılır.
        private static int GetSeed(string name)
        {
            int sum = 7;
            foreach (char letter in name)
            {
                sum = ((sum * 31) + letter) & 0xFFFFFF;
            }

            return sum;
        }
    }

    /// <summary>Büyük zararda ipi kopan etiket düşer. Kutlama rengi ya da para yağmuru yoktur.</summary>
    internal sealed class SnappedTag : StageEffect
    {
        private const float HoldTime = 0.34f;
        private const float TagWidth = 150f;
        private const float TagHeight = 88f;

        private readonly Point center;
        private readonly string text;

        public SnappedTag(Point center, string text)
            : base(1.25f)
        {
            this.center = center;
            this.text = text;
        }

        public override void Draw(Painter painter, float time)
        {
            GetPlacement(time, out Point at, out float turn, out float scale);
            float ropeTop = center.Y - 150f;
            float snap = Ease.OutCubic(Ease.Span(time, HoldTime, 0.18f));
            float ropeEnd = Maths.Lerp(center.Y - (TagHeight / 2f) + 10f, ropeTop + 30f, snap);
            painter.Begin().To(center.X, ropeTop).To(center.X + (snap * 14f), ropeEnd).Stroke(Props.Outline, 5f);
            Props.PriceTag(painter, at.X, at.Y, TagWidth, TagHeight, turn, scale, Props.Paper, Props.PaperLip);
        }

        public override void CollectTexts(List<TextSprite> texts, float time)
        {
            GetPlacement(time, out Point at, out float turn, out float scale);
            texts.Add(new TextSprite(text, at.X - (Maths.Sin(turn) * 12f), at.Y + (Maths.Cos(turn) * 12f), 24f, TextTone.Loss, 1f, scale, turn * 360f / Maths.Tau));
        }

        private void GetPlacement(float time, out Point at, out float turn, out float scale)
        {
            float land = Ease.InQuad(Ease.Span(time, HoldTime, 0.26f));
            float settle = Ease.Wobble(Ease.Span(time, HoldTime + 0.26f, 0.35f), 1f);
            at = new Point(center.X, center.Y + (land * 56f) - (Math.Abs(settle) * 12f));
            turn = (Ease.Wobble(time / HoldTime, 1f) * 0.12f) + (land * 0.16f);
            scale = Maths.Lerp(0.9f, 1f, Maths.OutBack(time / 0.16f)) * (1f - Ease.InCubic(Ease.Span(time, Duration - 0.18f, 0.18f)));
        }
    }

    /// <summary>Vergi fişi üst çubuğun altından çıkar, satırı kalemle yazılır, geri çekilir.</summary>
    internal sealed class TaxReceipt : StageEffect
    {
        public const float WriteTime = 0.22f;
        private const float PaperWidth = 156f;
        private const float PaperHeight = 104f;

        private readonly Point purse;
        private readonly float left;
        private readonly string text;

        public TaxReceipt(Point purse, string text)
            : base(1.3f)
        {
            this.purse = purse;
            this.text = text;
            left = Math.Max(14f, purse.X - (PaperWidth / 2f));
        }

        public override void Draw(Painter painter, float time)
        {
            float top = GetTop(time), open = GetOpen(time);
            float height = PaperHeight * open;
            if (height < 12f)
            {
                return;
            }

            painter.Begin().To(left, top).To(left + PaperWidth, top).To(left + PaperWidth, top + height);

            // Alt kenar yırtılmış fiş gibi tırtıklıdır.
            const int Teeth = 8;
            for (int tooth = Teeth * 2 - 1; tooth >= 0; tooth--)
            {
                painter.To(left + (PaperWidth * tooth / (Teeth * 2f)), top + height + (tooth % 2 == 0 ? 0f : 7f));
            }

            painter.Fill(Props.Paper).Stroke(Props.Outline, 2.4f, -1f, true);
            float ink = Ease.InOutCubic(Ease.Span(time, WriteTime, 0.34f));
            if (open > 0.98f && ink > 0f)
            {
                float y = top + 82f;
                painter.Begin().To(left + 18f, y);
                for (int i = 1; i <= 10; i++)
                {
                    painter.To(left + 18f + ((PaperWidth - 36f) * ink * i / 10f), y + (i % 2 == 0 ? 0f : 2.2f));
                }

                painter.Stroke(Props.RedLip, 3f);
            }
        }

        public override void CollectTexts(List<TextSprite> texts, float time)
        {
            if (GetOpen(time) < 0.98f)
            {
                return;
            }

            float top = GetTop(time), x = left + (PaperWidth / 2f);
            texts.Add(new TextSprite("Vergi", x, top + 26f, 16f, TextTone.Ink));
            texts.Add(new TextSprite(text, x, top + 56f, 24f, TextTone.Loss, Ease.Span(time, WriteTime, 0.1f)));
        }

        private float GetTop(float time) => purse.Y + 26f;

        private float GetOpen(float time) =>
            Ease.OutCubic(time / 0.2f) * (1f - Ease.InCubic(Ease.Span(time, Duration - 0.18f, 0.18f)));
    }

    /// <summary>Marka mührü ve tabelası: ekranı kaplayan tek büyük kutlama. Dokununca geçilir.</summary>
    internal sealed class BrandCeremony : StageEffect
    {
        public const float SealTime = 0.42f;

        /// <summary>Mühür değdiği anda her şey bir an durur; ağırlık hissini bu verir.</summary>
        public const float HitPause = 0.07f;
        private const float SignTime = SealTime + HitPause + 0.18f;
        private const float FadeTime = 0.25f;

        private readonly float width;
        private readonly float height;
        private readonly string title;
        private readonly bool isStill;

        public BrandCeremony(float width, float height, string title, bool isStill)
            : base(isStill ? 1.6f : 2.5f)
        {
            this.width = width;
            this.height = height;
            this.title = title;
            this.isStill = isStill;
        }

        private Point Center => new Point(width / 2f, height * 0.4f);

        private float SignWidth => Math.Min(width - 40f, 310f);

        public override void Draw(Painter painter, float time)
        {
            float fade = GetFade(time);
            painter.Begin().To(0f, 0f).To(width, 0f).To(width, height).To(0f, height).Fill(Props.Outline.Fade(0.72f * fade));
            float sign = isStill ? 1f : Maths.OutBack(Ease.Span(time, SignTime, 0.36f));
            if (sign > 0.05f && fade > 0.5f)
            {
                painter.Push().Move(Center.X, Center.Y + 118f).Scale(sign, 1f);
                Props.WoodSign(painter, 0f, 0f, SignWidth, 78f, 60f);
                painter.Pop();
            }

            if (!isStill && time > SealTime + HitPause)
            {
                float since = time - SealTime - HitPause;
                Bunting.Draw(painter, width, height, since, fade);
                Props.Burst(painter, Center.X, Center.Y, 150f, since / 0.5f, Props.Gold, 12);
            }

            float drop = isStill ? 1f : Ease.InQuad(Ease.Span(time, SealTime - 0.2f, 0.2f));
            if (drop > 0f && fade > 0.5f)
            {
                float thump = isStill ? 0f : Ease.Wobble(Ease.Span(time, SealTime + HitPause, 0.4f), 1.5f);
                Props.WaxSeal(painter, Center.X, Center.Y, 84f * Maths.Lerp(2.4f, 1f, drop) * (1f - (thump * 0.08f)), Maths.Lerp(0.5f, -0.12f, drop));
            }
        }

        public override void CollectTexts(List<TextSprite> texts, float time)
        {
            float shown = isStill ? 1f : Ease.Span(time, SignTime + 0.14f, 0.12f);
            float size = Math.Min(28f, (SignWidth - 50f) / Math.Max(1f, title.Length * 0.62f));
            texts.Add(new TextSprite(title, Center.X, Center.Y + 118f, size, TextTone.OnWood, shown * GetFade(time)));
        }

        private float GetFade(float time) => Math.Min(Ease.Span(time, 0f, 0.14f), 1f - Ease.Span(time, Duration - FadeTime, FadeTime));
    }

    /// <summary>Sezon tabelası iplerle iner, iki kez sallanır, yukarı çekilir.</summary>
    internal sealed class SeasonSign : StageEffect
    {
        private const float DropTime = 0.38f;

        private readonly float width;
        private readonly float height;
        private readonly string title;
        private readonly bool isStill;

        public SeasonSign(float width, float height, string title, bool isStill)
            : base(1.9f)
        {
            this.width = width;
            this.height = height;
            this.title = title;
            this.isStill = isStill;
        }

        private float SignWidth => Math.Min(width - 48f, 290f);

        public override void Draw(Painter painter, float time)
        {
            if (!isStill)
            {
                Bunting.Draw(painter, width, height, time - DropTime, 1f - Ease.Span(time, Duration - 0.2f, 0.2f));
            }

            GetPlacement(time, out float y, out float turn);
            painter.Push().TurnAt(width / 2f, y - 220f, turn);
            Props.WoodSign(painter, width / 2f, y, SignWidth, 84f, y + 40f);
            painter.Pop();
        }

        public override void CollectTexts(List<TextSprite> texts, float time)
        {
            GetPlacement(time, out float y, out float turn);
            float size = Math.Min(26f, (SignWidth - 50f) / Math.Max(1f, title.Length * 0.6f));
            texts.Add(new TextSprite(title, (width / 2f) - (Maths.Sin(turn) * 220f), y - 220f + (Maths.Cos(turn) * 220f), size, TextTone.OnWood, 1f, 1f, turn * 360f / Maths.Tau));
        }

        private void GetPlacement(float time, out float y, out float turn)
        {
            float rest = height * 0.34f;
            float shown = Maths.OutBack(time / DropTime) * (1f - Ease.InCubic(Ease.Span(time, Duration - 0.26f, 0.26f)));
            y = isStill ? rest : Maths.Lerp(-90f, rest, shown);
            turn = isStill ? 0f : Ease.Wobble(Ease.Span(time, DropTime * 0.6f, 1.1f), 2f) * 0.12f;
        }
    }

    /// <summary>Kutlamalarda savrulan üçgen çarşı bayrakları.</summary>
    internal static class Bunting
    {
        private const int FlagCount = 26;
        private const float FallSpeed = 210f;

        public static void Draw(Painter painter, float width, float height, float time, float opacity)
        {
            if (time <= 0f || opacity <= 0f)
            {
                return;
            }

            Ink[] inks = { Props.Red, Props.Gold, Props.Green, Props.Orange, Props.Paper };
            for (int flag = 0; flag < FlagCount; flag++)
            {
                float speed = FallSpeed * (0.7f + (Maths.Hash(flag, 21) * 0.7f));
                float y = -30f - (Maths.Hash(flag, 22) * 160f) + (time * speed);
                if (y < -20f || y > height + 20f)
                {
                    continue;
                }

                float x = (Maths.Hash(flag, 23) * width) + (Maths.Sin((time * 3f) + flag) * 16f);
                float flip = Maths.Cos((time * (4f + (Maths.Hash(flag, 24) * 4f))) + flag);
                painter.Push().Move(x, y).Turn(Maths.Sin((time * 2.2f) + flag) * 0.7f).Scale(1f, 0.35f + (0.65f * Math.Abs(flip)));
                painter.Begin().To(-9f, -8f).To(9f, -8f).To(0f, 13f).Fill(inks[flag % inks.Length].Fade(opacity)).Stroke(Props.Outline.Fade(opacity), 1.8f, -1f, true);
                painter.Pop();
            }
        }
    }
}

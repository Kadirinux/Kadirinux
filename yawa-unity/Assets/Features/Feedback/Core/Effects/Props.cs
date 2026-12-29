using Yawa.Companions.Core;
using Yawa.Shared.Art;
using Yawa.Shared.Theme;

namespace Yawa.Feedback.Core
{
    /// <summary>
    /// Efektlerde uçan ve düşen çarşı eşyaları. Karakterlerle aynı dil: kalın koyu dış çizgi,
    /// iki tonlu düz renk; bulanık gölge ve parlama yok.
    /// </summary>
    internal static class Props
    {
        public static readonly Ink Outline = Ink.Hex(0x3A2430);
        public static readonly Ink Gold = PainterIconCanvas.GetInk(Palette.Gold);
        public static readonly Ink GoldLip = PainterIconCanvas.GetInk(Palette.GoldLip);
        public static readonly Ink Green = PainterIconCanvas.GetInk(Palette.Green);
        public static readonly Ink Red = PainterIconCanvas.GetInk(Palette.Red);
        public static readonly Ink RedLip = PainterIconCanvas.GetInk(Palette.RedLip);
        public static readonly Ink Purple = PainterIconCanvas.GetInk(Palette.Purple);
        public static readonly Ink PurpleLip = PainterIconCanvas.GetInk(Palette.PurpleLip);
        public static readonly Ink Orange = PainterIconCanvas.GetInk(Palette.Orange);
        public static readonly Ink Blue = PainterIconCanvas.GetInk(Palette.Blue);
        public static readonly Ink BlueLip = PainterIconCanvas.GetInk(Palette.BlueLip);
        public static readonly Ink Paper = Ink.Hex(0xFFF6E0);
        public static readonly Ink PaperLip = Ink.Hex(0xE6D3AC);
        public static readonly Ink Wood = Ink.Hex(0xC98648);
        public static readonly Ink WoodLip = Ink.Hex(0x8F5A2C);
        public static readonly Ink White = Ink.Hex(0xFFFFFF);

        private const float OutlineWidth = 2.4f;
        private const float IconArtSize = 100f;

        private static readonly PainterIconCanvas Icons = new PainterIconCanvas();

        /// <summary>Ürünü (x, y) ortada olacak biçimde, ezilme ve dönmeyle çizer.</summary>
        public static void Product(Painter painter, string iconKey, float x, float y, float size, float radians = 0f, float stretch = 1f)
        {
            float scale = size / IconArtSize;
            painter.Push().Move(x, y).Turn(radians).Scale(scale / stretch, scale * stretch).Move(-IconArtSize / 2f, -IconArtSize / 2f);
            ProductArt.Draw(iconKey, Icons.On(painter));
            painter.Pop();
        }

        /// <param name="spin">Paranın dikey eksende dönüşü; yandan görünürken incelir.</param>
        public static void Coin(Painter painter, float x, float y, float radius, float spin)
        {
            float face = Maths.Cos(spin);
            float width = radius * System.Math.Max(0.22f, System.Math.Abs(face));
            painter.Ellipse(x + (radius * 0.16f), y + (radius * 0.12f), width, radius).Fill(GoldLip).Stroke(Outline, OutlineWidth, -1f, true);
            painter.Ellipse(x, y, width, radius).Fill(Gold).Stroke(Outline, OutlineWidth * 0.8f, -1f, true);
            if (width > radius * 0.5f)
            {
                // Yawa'nın Y harfi, para döndükçe onunla daralır.
                float k = width * 0.45f, h = radius * 0.5f;
                painter.Begin().To(x - k, y - h).To(x, y).To(x + k, y - h).Stroke(GoldLip, radius * 0.24f);
                painter.Begin().To(x, y).To(x, y + h).Stroke(GoldLip, radius * 0.24f);
            }
        }

        /// <summary>Çarpma anını gösteren, dışa doğru açılıp incelen kısa çizgiler.</summary>
        public static void Burst(Painter painter, float x, float y, float radius, float t, Ink ink, int rays = 8)
        {
            // Çok incelen çizgiler ekranda benek gibi kalır; sonu çizilmez.
            if (t <= 0f || t >= 0.85f)
            {
                return;
            }

            float outer = radius * (0.55f + (0.75f * Ease.OutCubic(t)));
            float inner = radius * (0.35f + (0.95f * Ease.OutQuad(t)));
            float width = 4.5f * (1f - t);
            for (int ray = 0; ray < rays; ray++)
            {
                float angle = ((ray + 0.5f) * Maths.Tau / rays) + (Maths.Hash(ray, 3) * 0.3f);
                float cos = Maths.Cos(angle), sin = Maths.Sin(angle);
                painter.Begin()
                    .To(x + (cos * System.Math.Min(inner, outer - 1f)), y + (sin * System.Math.Min(inner, outer - 1f)))
                    .To(x + (cos * outer), y + (sin * outer))
                    .Stroke(ink, width, width * 0.4f);
            }
        }

        /// <summary>İpi yukarıda, köşesi kesik fiyat etiketi. (x, y) etiketin ortasıdır.</summary>
        public static void PriceTag(Painter painter, float x, float y, float width, float height, float radians, float scale, Ink fill, Ink lip)
        {
            float halfWidth = width / 2f, halfHeight = height / 2f;
            painter.Push().Move(x, y).Turn(radians).Scale(scale, scale);
            painter.Push().Move(0f, 5f);
            TagPath(painter, halfWidth, halfHeight).Fill(lip).Stroke(Outline, OutlineWidth, -1f, true);
            painter.Pop();
            TagPath(painter, halfWidth, halfHeight).Fill(fill).Stroke(Outline, OutlineWidth, -1f, true);
            painter.Ellipse(0f, -halfHeight + 12f, 5f, 5f).Fill(Paper).Stroke(Outline, OutlineWidth * 0.8f, -1f, true);
            painter.Pop();
        }

        private static Painter TagPath(Painter painter, float halfWidth, float halfHeight) => painter.Begin()
            .To(-halfWidth + 18f, -halfHeight).To(halfWidth - 18f, -halfHeight).To(halfWidth, -halfHeight + 18f)
            .To(halfWidth, halfHeight).To(-halfWidth, halfHeight).To(-halfWidth, -halfHeight + 18f);

        /// <summary>İki ipe asılı ahşap tabela.</summary>
        public static void WoodSign(Painter painter, float x, float y, float width, float height, float ropeLength)
        {
            float left = x - (width / 2f), top = y - (height / 2f);
            foreach (float ropeX in new[] { left + 26f, left + width - 26f })
            {
                painter.Begin().To(ropeX, top - ropeLength).To(ropeX, top + 8f).Stroke(Outline, 6f);
                painter.Begin().To(ropeX, top - ropeLength).To(ropeX, top + 8f).Stroke(PaperLip, 2.6f);
            }

            painter.RoundRect(left, top + 7f, width, height, 12f).Fill(WoodLip).Stroke(Outline, 3f, -1f, true);
            painter.RoundRect(left, top, width, height, 12f).Fill(Wood).Stroke(Outline, 3f, -1f, true);
            painter.Begin().To(left + 14f, top + (height * 0.3f)).To(left + (width * 0.42f), top + (height * 0.26f)).Stroke(WoodLip, 2f, 0.6f);
            painter.Begin().To(left + (width * 0.55f), top + (height * 0.8f)).To(left + width - 16f, top + (height * 0.76f)).Stroke(WoodLip, 2f, 0.6f);
            foreach (float nailX in new[] { left + 26f, left + width - 26f })
            {
                painter.Ellipse(nailX, top + 10f, 3.4f, 3.4f).Fill(GoldLip).Stroke(Outline, 1.4f, -1f, true);
            }
        }

        /// <summary>Bal mumu mühür: tırtıklı kenar, ortada taç.</summary>
        public static void WaxSeal(Painter painter, float x, float y, float radius, float radians)
        {
            const int Scallops = 14;
            painter.Push().Move(x, y).Turn(radians);
            for (int layer = 0; layer < 2; layer++)
            {
                painter.Push().Move(0f, layer == 0 ? radius * 0.1f : 0f);
                painter.Begin();
                for (int i = 0; i < Scallops * 2; i++)
                {
                    float angle = i * Maths.Tau / (Scallops * 2f), r = radius * (i % 2 == 0 ? 1.04f : 0.93f);
                    painter.To(Maths.Cos(angle) * r, Maths.Sin(angle) * r);
                }

                painter.Blob().Fill(layer == 0 ? PurpleLip : Purple).Stroke(Outline, 3f, -1f, true);
                painter.Pop();
            }

            painter.Ellipse(0f, 0f, radius * 0.7f, radius * 0.7f).Stroke(PurpleLip, 3f, -1f, true);
            Product(painter, "altin_tac", 0f, -radius * 0.03f, radius * 0.92f);
            painter.Pop();
        }

        /// <summary>Yürüyen küçük çarşılı. Rengi adından gelir, aynı kişi hep aynı görünür.</summary>
        /// <param name="step">Adım döngüsü; her tam sayı bir adımdır.</param>
        public static void Townsperson(Painter painter, float x, float y, float scale, int seed, float step)
        {
            Ink[] coats = { Red, Blue, Green, Orange, Purple };
            Ink[] skins = { Ink.Hex(0xF2C194), Ink.Hex(0xD9995F), Ink.Hex(0x9A6238) };
            Ink coat = coats[(int)(Maths.Hash(seed, 1) * 0.999f * coats.Length)];
            Ink skin = skins[(int)(Maths.Hash(seed, 2) * 0.999f * skins.Length)];
            float bounce = System.Math.Abs(Maths.Sin(step * Maths.Tau / 2f));
            float swing = Maths.Sin(step * Maths.Tau / 2f);

            // Ayaklar yerde kalır, gövde her adımda zıplar.
            painter.Push().Move(x, y).Scale(scale, scale);
            painter.Ellipse(-7f + (swing * 6f), -3f, 6f, 4f).Fill(Outline);
            painter.Ellipse(7f - (swing * 6f), -3f, 6f, 4f).Fill(Outline);
            painter.Move(0f, -bounce * 7f).Turn(swing * 0.09f);
            painter.Begin().To(-15f, -6f).To(-13f, -26f).To(0f, -34f).To(13f, -26f).To(15f, -6f).To(0f, -3f)
                .Blob().Solid(coat, Ink.Mix(coat, Outline, 0.28f), 6f, Outline, OutlineWidth);
            painter.Ellipse(0f, -42f, 13f, 12f).Solid(skin, Ink.Mix(skin, Outline, 0.2f), 4f, Outline, OutlineWidth);
            painter.Begin().To(-14f, -46f).To(-9f, -58f).To(6f, -59f).To(14f, -46f).To(0f, -49f)
                .Blob().Fill(Paper).Stroke(Outline, OutlineWidth, -1f, true);
            painter.Ellipse(-6f, -41f, 1.8f, 2.4f).Fill(Outline);
            painter.Ellipse(3f, -41f, 1.8f, 2.4f).Fill(Outline);
            painter.Begin().To(-6f, -36f).To(-2f, -33.5f).To(3f, -36f).Curve().Stroke(Outline, 1.8f);
            // El sallama: kol adımla ters yönde oynar.
            painter.Begin().To(12f, -24f).To(20f, -30f - (swing * 5f)).To(22f, -40f - (swing * 5f)).Curve().Stroke(Outline, 9f);
            painter.Begin().To(12f, -24f).To(20f, -30f - (swing * 5f)).To(22f, -40f - (swing * 5f)).Curve().Stroke(coat, 4.6f);
            painter.Pop();
        }
    }
}

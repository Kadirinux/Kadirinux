using System;
using Yawa.Companions.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>
    /// Semtlerin arka planı. Her semt başka bir saatte ve başka renktedir: mahalle sabah, liman öğle,
    /// antikacılar lamba ışığında. Pahalı olduğu için yalnızca semt ya da ekran boyu değişince çizilir.
    /// </summary>
    internal static class Backdrop
    {
        public const float Width = 360f;

        private static Ink H(uint rgb) => Ink.Hex(rgb);

        public static void Draw(Painter p, StreetId street, float height, float floor)
        {
            switch (street)
            {
                case StreetId.Harbour: Harbour(p, floor); break;
                case StreetId.Antiques: Antiques(p, floor); break;
                default: Neighbourhood(p, floor); break;
            }

            p.RoundRect(0f, floor, Width, height - floor, 0f).Fill(Paint.TileDark);
        }

        private static void Sky(Painter p, Ink top, Ink bottom, float floor) => p.RoundRect(0f, 0f, Width, floor, 0f).FillFade(top, bottom, 0f, floor);

        // ---------------------------------------------------------------- mahalle

        private static void Neighbourhood(Painter p, float floor)
        {
            Sky(p, H(0xFF8F5C), H(0xFFE3A1), floor);
            p.Glow(262f, floor * 0.42f, 150f, H(0xFFF6C9).Fade(0.95f));
            p.Ellipse(262f, floor * 0.42f, 34f, 34f).Fill(H(0xFFFBE2));
            Cloud(p, 70f, floor * 0.34f, 1f, H(0xFFD9B0));
            Cloud(p, 310f, floor * 0.27f, 0.8f, H(0xFFD0A6));

            // Uzakta cami ve ev silueti, tek renk.
            Ink far = H(0xF29A6B);
            p.Ellipse(168f, floor - 96f, 44f, 40f).Fill(far);
            p.RoundRect(118f, floor - 98f, 100f, 98f, 0f).Fill(far);
            foreach (float x in new[] { 108f, 222f })
            {
                p.RoundRect(x, floor - 176f, 9f, 176f, 2f).Fill(far);
                p.Begin().To(x - 2f, floor - 174f).To(x + 4.5f, floor - 200f).To(x + 11f, floor - 174f).Fill(far);
            }

            House(p, -26f, floor, 118f, 214f, H(0xD94F3D), H(0xA83432), H(0x2F7A55));
            House(p, 278f, floor, 118f, 238f, H(0x3D8F6B), H(0x246349), H(0xF7E2B5));
            House(p, 78f, floor, 62f, 138f, H(0xF5B52E), H(0xCC8416), H(0xB53A38));
            House(p, 226f, floor, 62f, 150f, H(0xF08A6A), H(0xC25A48), H(0x3E5FB0));
            Garland(p, 66f, floor - 176f, 292f, floor - 192f, 34f);
        }

        /// <summary>Cumbalı ahşap ev.</summary>
        private static void House(Painter p, float x, float floor, float width, float height, Ink wall, Ink shade, Ink trim)
        {
            float top = floor - height;
            p.RoundRect(x, top, width, height, 2f).Fill(wall).Stroke(Paint.Line, 4f, -1f, true);
            for (float y = top + 14f; y < floor; y += 13f) p.Begin().To(x + 3f, y).To(x + width - 3f, y).Stroke(shade.Fade(0.55f), 2f);
            p.Begin().To(x - 12f, top + 3f).To(x + 12f, top - 22f).To(x + width - 12f, top - 22f).To(x + width + 12f, top + 3f).Fill(H(0xB5452F)).Stroke(Paint.Line, 4f, -1f, true);
            for (int i = 1; i < 6; i++) p.Begin().To(x + (i * width / 6f), top - 21f).To(x + (i * width / 6f), top + 1f).Stroke(H(0x842B28), 3f);
            bool isWide = width > 90f;
            int columns = isWide ? 2 : 1;
            float cell = width / columns;
            for (int row = 0; row < (int)((height - 20f) / 66f); row++)
                for (int column = 0; column < columns; column++)
                {
                    float cx = x + (cell * (column + 0.5f)), cy = top + 22f + (row * 66f);
                    if (row == 0 && isWide) p.RoundRect(cx - 24f, cy - 8f, 48f, 58f, 4f).Fill(shade).Stroke(Paint.Line, 3.4f, -1f, true);
                    p.RoundRect(cx - 12f, cy, 24f, 36f, 11f).Fill(H(0xFFE9A8)).Stroke(Paint.Line, 3.4f, -1f, true);
                    p.Begin().To(cx, cy + 2f).To(cx, cy + 34f).Stroke(trim, 3f);
                    for (int side = -1; side <= 1; side += 2) p.RoundRect(cx + (side * 18f) - 5f, cy + 2f, 10f, 34f, 2f).Fill(trim).Stroke(Paint.Line, 2.6f, -1f, true);
                    // Pencere önünde sardunya.
                    p.RoundRect(cx - 14f, cy + 36f, 28f, 7f, 2f).Fill(H(0x8E4526)).Stroke(Paint.Line, 2.6f, -1f, true);
                    for (int i = -1; i <= 1; i++) p.Ellipse(cx + (i * 9f), cy + 32f, 5.5f, 5f).Fill(i == 0 ? H(0xFF6B7D) : Paint.LeafDark);
                }
        }

        private static void Cloud(Painter p, float x, float y, float size, Ink color)
        {
            p.Push().Move(x, y).Scale(size, size);
            p.RoundRect(-46f, 0f, 92f, 18f, 9f).Fill(color);
            p.Ellipse(-14f, 0f, 22f, 17f).Fill(color);
            p.Ellipse(15f, 3f, 17f, 13f).Fill(color);
            p.Pop();
        }

        /// <summary>İpe dizili üçgen bayraklar.</summary>
        private static void Garland(Painter p, float x0, float y0, float x1, float y1, float sag)
        {
            Ink[] colors = { Paint.Pomegranate, Paint.Turmeric, Paint.Leaf, Paint.White, Paint.Navy };
            const int Count = 11;
            p.Begin();
            for (int i = 0; i <= Count; i++) p.To(Rope(x0, y0, x1, y1, sag, i / (float)Count));
            p.Stroke(Paint.Line, 2.6f);
            for (int i = 0; i < Count; i++)
            {
                Point a = Rope(x0, y0, x1, y1, sag, (i + 0.14f) / Count), b = Rope(x0, y0, x1, y1, sag, (i + 0.86f) / Count);
                p.Begin().To(a).To(b).To((a.X + b.X) / 2f, ((a.Y + b.Y) / 2f) + 19f).Fill(colors[i % colors.Length]).Stroke(Paint.Line, 2.6f, -1f, true);
            }
        }

        private static Point Rope(float x0, float y0, float x1, float y1, float sag, float t) =>
            new Point(Maths.Lerp(x0, x1, t), Maths.Lerp(y0, y1, t) + (sag * 4f * t * (1f - t)));

        // ---------------------------------------------------------------- liman

        private static void Harbour(Painter p, float floor)
        {
            Sky(p, H(0x3F74D9), H(0xCFE2FF), floor);
            Cloud(p, 92f, floor * 0.36f, 1.2f, Paint.White);
            Cloud(p, 290f, floor * 0.44f, 0.9f, H(0xF3F8FF));
            float sea = floor - 92f;

            // Karşı kıyı ve kule.
            Ink shore = H(0x6D92DD);
            p.Begin().To(0f, sea).To(0f, sea - 34f).To(60f, sea - 52f).To(120f, sea - 38f).To(200f, sea - 60f).To(280f, sea - 40f).To(360f, sea - 56f).To(360f, sea).Fill(shore);
            for (int i = 0; i < 14; i++) p.RoundRect(6f + (i * 26f), sea - 26f - (i * 37 % 17), 17f, 30f + (i * 37 % 17), 1f).Fill(H(i % 2 == 0 ? 0x5C81CFu : 0x7FA2E6u));
            p.RoundRect(228f, sea - 118f, 34f, 118f, 2f).Fill(H(0x4C6FBF));
            p.Begin().To(222f, sea - 116f).To(245f, sea - 162f).To(268f, sea - 116f).Fill(H(0x3A58A3));

            p.RoundRect(0f, sea, Width, 92f, 0f).FillFade(H(0x2A5CC4), H(0x173C8F), sea, floor);
            for (int i = 0; i < 15; i++)
            {
                float x = 12f + (i * 67 % 350), y = sea + 10f + (i * 29 % 76);
                p.Begin().To(x - 13f, y).To(x, y - 4f).To(x + 13f, y).Curve().Stroke(H(0x7FA8F2), 3f);
            }

            Boat(p, 70f, sea + 22f, 1.1f, Paint.Pomegranate);
            Boat(p, 306f, sea + 34f, 1.4f, Paint.Turmeric);

            // İskele direkleri ve sandıklar.
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? 14f : 332f;
                p.RoundRect(x, floor - 70f, 18f, 70f, 4f).Solid(Paint.Wood, Paint.WoodDark, 6f, Paint.Line, 4f);
                p.RoundRect(x - 3f, floor - 52f, 24f, 9f, 4f).Fill(Paint.PaperDark).Stroke(Paint.Line, 3f, -1f, true);
            }

            foreach ((float x, float y) in new[] { (150f, floor * 0.3f), (186f, floor * 0.35f), (246f, floor * 0.27f) })
                p.Begin().To(x - 12f, y - 5f).To(x - 5f, y - 8f).To(x, y).To(x + 5f, y - 8f).To(x + 12f, y - 5f).Curve().Stroke(Paint.Line, 3f);
        }

        private static void Boat(Painter p, float x, float y, float size, Ink sail)
        {
            p.Push().Move(x, y).Scale(size, size);
            p.Begin().To(0f, 4f).To(0f, -58f).Stroke(Paint.Line, 4f);
            p.Begin().To(4f, -56f).To(34f, -6f).To(4f, -6f).Fill(sail).Stroke(Paint.Line, 3f, -1f, true);
            p.Begin().To(-4f, -46f).To(-25f, -6f).To(-4f, -6f).Fill(Paint.White).Stroke(Paint.Line, 3f, -1f, true);
            p.Begin().To(-37f, 0f).To(40f, 0f).To(27f, 17f).To(-25f, 17f).Solid(Paint.Wood, Paint.WoodDark, 5f, Paint.Line, 3.4f);
            p.Pop();
        }

        // ---------------------------------------------------------------- antikacılar

        private static void Antiques(Painter p, float floor)
        {
            Sky(p, H(0x7A2430), H(0xD9653A), floor);
            // Kapalı çarşı: iç içe küçülen kemerler derinlik verir.
            Ink[] arches = { H(0x8E2C33), H(0xAE4234), H(0xD06A3A), H(0xF0A04C), H(0xFFD583) };
            for (int i = 0; i < arches.Length; i++)
            {
                float half = 172f - (i * 32f), top = (floor * 0.2f) + (i * 27f);
                Arch(p, 180f, top, half, floor);
                p.Fill(arches[i]);
                Arch(p, 180f, top, half, floor);
                p.Stroke(H(0x5A1C2A).Fade(0.9f), 5f - (i * 0.7f), -1f, true);
                for (int k = 0; k < 9 && i < 3; k++)
                {
                    float angle = Maths.Tau / 2f * (k + 0.5f) / 9f, r = half - 9f;
                    p.Ellipse(180f - (Maths.Cos(angle) * r), top + half - (Maths.Sin(angle) * r), 4f - i, 4f - i).Fill(H(0xFFC95C));
                }
            }

            p.Glow(180f, floor - 60f, 130f, H(0xFFF1BE).Fade(0.8f));

            // Yan duvarlarda asılı halılar.
            Carpet(p, 2f, floor - 196f, 50f, 120f, Paint.Navy, Paint.Turmeric);
            Carpet(p, 308f, floor - 206f, 50f, 128f, Paint.Tile, Paint.PomegranateLight);

            Lantern(p, 74f, floor * 0.2f, floor * 0.4f, H(0x2FAE66), 0.95f);
            Lantern(p, 286f, floor * 0.2f, floor * 0.43f, H(0xF2486A), 1.05f);
            Lantern(p, 126f, floor * 0.2f, floor * 0.3f, H(0xFFB81F), 0.7f);
            Lantern(p, 240f, floor * 0.2f, floor * 0.29f, H(0x5C83E0), 0.7f);
        }

        private static void Arch(Painter p, float x, float top, float half, float floor)
        {
            const int Steps = 22;
            p.Begin().To(x + half, floor + 6f);
            for (int i = 0; i <= Steps; i++)
            {
                float angle = i * Maths.Tau / 2f / Steps;
                p.To(x + (Maths.Cos(angle) * half), top + half - (Maths.Sin(angle) * half));
            }

            p.To(x - half, floor + 6f);
        }

        private static void Carpet(Painter p, float x, float y, float width, float height, Ink field, Ink motif)
        {
            p.RoundRect(x, y, width, height, 2f).Fill(Paint.Pomegranate).Stroke(Paint.Line, 4f, -1f, true);
            p.RoundRect(x + 7f, y + 7f, width - 14f, height - 14f, 1f).Fill(field);
            for (int i = 0; i < 3; i++)
            {
                float cx = x + (width / 2f), cy = y + (height * (0.22f + (i * 0.28f)));
                p.Begin().To(cx, cy - 15f).To(cx + 14f, cy).To(cx, cy + 15f).To(cx - 14f, cy).Fill(motif);
                p.Begin().To(cx, cy - 7f).To(cx + 7f, cy).To(cx, cy + 7f).To(cx - 7f, cy).Fill(Paint.White);
            }

            for (int i = 0; i < 6; i++) p.Begin().To(x + 5f + (i * 8f), y + height).To(x + 5f + (i * 8f), y + height + 8f).Stroke(Paint.Paper, 3f);
        }

        private static void Lantern(Painter p, float x, float top, float y, Ink color, float size)
        {
            p.Begin().To(x, top).To(x, y).Stroke(Paint.Line, 2.6f);
            p.Glow(x, y + 24f, 66f * size, Ink.Mix(color, Paint.White, 0.45f).Fade(0.75f));
            p.Push().Move(x, y + 22f).Scale(size, size);
            p.Begin().To(-10f, -22f).To(-26f, -3f).To(-19f, 19f).To(0f, 27f).To(19f, 19f).To(26f, -3f).To(10f, -22f).Blob().Fill(color).Stroke(Paint.Line, 4f, -1f, true);
            for (int i = -1; i <= 1; i++) p.Ellipse(i * 13f, 1f, 5.5f, 9f).Fill(Ink.Mix(color, Paint.White, 0.7f));
            p.RoundRect(-11f, -30f, 22f, 9f, 3f).Fill(Paint.Turmeric).Stroke(Paint.Line, 3.4f, -1f, true);
            p.Begin().To(0f, 27f).To(0f, 40f).Stroke(Paint.Line, 7f, 4f);
            p.Pop();
        }
    }
}

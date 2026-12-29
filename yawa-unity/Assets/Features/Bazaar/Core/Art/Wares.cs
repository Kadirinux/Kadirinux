using System;
using Yawa.Companions.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>Mal, hazine ve uğur çizimleri. Hepsi (0,0) ortalı, yaklaşık 100 birimlik kareye sığar.</summary>
    internal static class Wares
    {
        private const float L = 5f;

        private static Ink H(uint rgb) => Ink.Hex(rgb);

        public static void Draw(Painter p, GoodId good, float x, float y, float size, float turn = 0f) =>
            Print(p, nameof(GoodId), (int)good, x, y, size, turn, scratch => PaintGoodId(scratch, good));

        private static void PaintGoodId(Painter p, GoodId good)
        {
            switch (good)
            {
                case GoodId.Bread: Bread(p); break;
                case GoodId.Apple: Apple(p); break;
                case GoodId.Phone: Phone(p); break;
                case GoodId.Computer: Computer(p); break;
                case GoodId.Gold: Gold(p); break;
                case GoodId.Car: Car(p); break;
                default: throw new ArgumentOutOfRangeException(nameof(good));
            }
        }

        public static void Draw(Painter p, TreasureId treasure, float x, float y, float size, float turn = 0f) =>
            Print(p, nameof(TreasureId), (int)treasure, x, y, size, turn, scratch => PaintTreasureId(scratch, treasure));

        private static void PaintTreasureId(Painter p, TreasureId treasure)
        {
            switch (treasure)
            {
                case TreasureId.DiamondSword: Sword(p); break;
                case TreasureId.GoldenCrown: Crown(p); break;
                case TreasureId.DragonEgg: Egg(p); break;
                case TreasureId.MagicLamp: Lamp(p); break;
                case TreasureId.Saz: Saz(p); break;
                case TreasureId.CopperEwer: Ewer(p); break;
                case TreasureId.Pearl: Pearl(p); break;
                case TreasureId.OldMap: Map(p); break;
                case TreasureId.Compass: Compass(p); break;
                default: throw new ArgumentOutOfRangeException(nameof(treasure));
            }
        }

        public static void Draw(Painter p, CharmId charm, float x, float y, float size, float turn = 0f) =>
            Print(p, nameof(CharmId), (int)charm, x, y, size, turn, scratch => PaintCharmId(scratch, charm));

        private static void PaintCharmId(Painter p, CharmId charm)
        {
            switch (charm)
            {
                case CharmId.EvilEye: EvilEye(p); break;
                case CharmId.Teapot: Teapot(p); break;
                case CharmId.Scales: Scales(p); break;
                case CharmId.WideAwning: Awning(p); break;
                case CharmId.GoldTooth: Tooth(p); break;
                case CharmId.Pomegranate: Pomegranate(p); break;
                case CharmId.Drum: Drum(p); break;
                case CharmId.Newspaper: Newspaper(p); break;
                case CharmId.Whistle: Whistle(p); break;
                default: throw new ArgumentOutOfRangeException(nameof(charm));
            }
        }

        /// <summary>Albümde henüz bulunmamış hazinenin yerindeki soru işareti.</summary>
        public static void Unknown(Painter p, float x, float y, float size, Ink color) =>
            Lettering.Sign.Draw(p, "?", x, y + (size * 0.28f), size * 0.8f, color, Align.Center);

        /// <summary>Kalıp iki boydan birinde alınır; büyüyüp küçülen eşya her karede yeni kalıp doğurmaz.</summary>
        private static void Print(Painter p, string name, int id, float x, float y, float size, float turn, Action<Painter> draw)
        {
            float mould = size > 80f ? 1f : 0.5f, scale = size / 100f / mould;
            p.Push().Move(x, y).Turn(turn).Scale(scale, scale);
            Prints.Draw(p, name, id, mould, 0f, scratch =>
            {
                scratch.Push().Scale(mould, mould);
                draw(scratch);
                scratch.Pop();
            });
            p.Pop();
        }

        private static Painter Path(Painter p, params float[] xy)
        {
            p.Begin();
            for (int index = 0; index < xy.Length; index += 2) p.To(xy[index], xy[index + 1]);
            return p;
        }

        private static Painter Edge(Painter p, float width = L) => p.Stroke(Paint.Line, width, -1f, true);

        private static void Shine(Painter p, float x, float y, float rx, float ry, float turn = -0.5f) =>
            p.Ellipse(x, y, rx, ry, turn).Fill(Paint.White.Fade(0.75f));

        // ---------------------------------------------------------------- mallar

        private static void Bread(Painter p)
        {
            // Çarşı somunu: yanları kabarık, üstünde üç çizik ve susam.
            Path(p, -46, 10, -40, -18, -18, -30, 14, -31, 40, -18, 47, 8, 40, 27, 0, 33, -40, 28).Blob().Solid(H(0xE8963A), H(0xB85F1C), 14f, Paint.Line, L);
            for (int i = -1; i <= 1; i++)
            {
                Path(p, (i * 25) - 9, -20, (i * 25) - 1, -23, (i * 25) + 10, 8, (i * 25) + 2, 12).Blob().Fill(H(0xFFDFA0));
                Path(p, (i * 25) - 9, -20, (i * 25) + 1, 12).Stroke(H(0xB85F1C), 2.6f);
            }

            for (int i = 0; i < 7; i++) p.Ellipse(-34 + (i * 11.5f), 17 + (i % 2 * 6), 2.6f, 1.8f, i).Fill(H(0xFFF0CC));
            Shine(p, -30, -14, 6f, 3f);
        }

        private static void Apple(Painter p)
        {
            Path(p, 0, -22, -20, -31, -41, -14, -39, 15, -20, 39, 0, 34, 20, 39, 39, 15, 41, -14, 20, -31).Blob()
                .Solid(H(0xE8323C), H(0xA3142F), 13f, Paint.Line, L);
            Path(p, 0, -20, 2, -34, 9, -44).Curve().Stroke(Paint.Line, 10f, 9f).Stroke(H(0x8A4B24), 4.5f);
            Path(p, 5, -30, 16, -46, 38, -44, 28, -28).Blob().Solid(Paint.Leaf, Paint.LeafDark, 5f, Paint.Line, 4.4f);
            Shine(p, -22, -10, 6f, 12f, 0.45f);
            p.Ellipse(-15, 9, 2.6f, 3.6f).Fill(Paint.White.Fade(0.6f));
        }

        private static void Phone(Painter p)
        {
            p.Push().Turn(0.13f);
            p.RoundRect(-27, -47, 54, 94, 12).Solid(H(0x3E4BA0), H(0x26306E), 8f, Paint.Line, L);
            p.RoundRect(-20, -37, 40, 66, 5).Fill(H(0xFFE07A));
            p.RoundRect(-20, -37, 40, 66, 5).ClipHere();
            p.Ellipse(9, -14, 13, 13).Fill(H(0xFF8A3D));
            Path(p, -30, 34, -14, -2, 0, 14, 12, 2, 32, 34).Fill(H(0xD63B62));
            p.EndClip();
            p.RoundRect(-20, -37, 40, 66, 5).Stroke(Paint.Line, 3f, -1f, true);
            p.Ellipse(0, 38, 4.4f, 4.4f).Fill(Paint.White);
            p.Pop();
        }

        private static void Computer(Painter p)
        {
            Path(p, -16, 22, 16, 22, 24, 44, -24, 44).Solid(H(0xC9B79C), H(0x957F68), 6f, Paint.Line, L);
            p.RoundRect(-46, -40, 92, 66, 11).Solid(H(0xF3E3C4), H(0xCBAE86), 9f, Paint.Line, L);
            p.RoundRect(-36, -31, 72, 45, 6).Fill(H(0x1E5B45)).Stroke(Paint.Line, 3.4f, -1f, true);
            // Ekranda satış çizgisi yükseliyor.
            Path(p, -28, 5, -14, -7, -2, -1, 12, -18, 27, -23).Stroke(H(0xA6EE5A), 4.6f);
            p.Ellipse(37, 20, 2.8f, 2.8f).Fill(Paint.Pomegranate);
            Path(p, -39, 40, 39, 40, 45, 49, -45, 49).Solid(H(0xE8D2AC), H(0xB79A74), 4f, Paint.Line, 4f);
        }

        private static void Gold(Painter p)
        {
            Bar(p, -23, 17);
            Bar(p, 23, 17);
            Bar(p, 0, -14);
            Star(p, 25, -34, 11, Paint.White);
        }

        private static void Bar(Painter p, float x, float y)
        {
            Path(p, x - 25, y + 17, x - 16, y - 7, x + 16, y - 7, x + 25, y + 17).Solid(Paint.Turmeric, Paint.TurmericDark, 7f, Paint.Line, 4.6f);
            Path(p, x - 16, y - 7, x - 10, y - 17, x + 10, y - 17, x + 16, y - 7).Fill(Paint.TurmericLight);
            Edge(p, 4.6f);
            p.RoundRect(x - 9, y + 1, 18, 7, 3).Fill(Paint.TurmericDark);
        }

        private static void Car(Painter p)
        {
            // Klasik dolmuş silueti.
            Path(p, -46, 18, -45, -4, -30, -9, -18, -32, 18, -33, 32, -9, 46, -4, 47, 18).Solid(H(0xFFB31F), H(0xD97B00), 10f, Paint.Line, L);
            Path(p, -24, -9, -14, -25, -2, -25, -2, -9).Fill(H(0xDDF0FF));
            Edge(p, 3.4f);
            Path(p, 4, -9, 4, -25, 16, -25, 25, -9).Fill(H(0xDDF0FF));
            Edge(p, 3.4f);
            for (int i = 0; i < 9; i++) p.RoundRect(-41 + (i * 9.4f), i % 2 == 0 ? 0 : 4, 9.4f, 4, 0).Fill(Paint.Line);
            p.Ellipse(42, 4, 4.4f, 5).Fill(H(0xFFF4C0)).Stroke(Paint.Line, 3f, -1f, true);
            p.RoundRect(-10, -41, 20, 9, 3).Fill(Paint.White).Stroke(Paint.Line, 3.4f, -1f, true);
            for (int side = -1; side <= 1; side += 2)
            {
                p.Ellipse(side * 26, 21, 13, 13).Fill(H(0x4A3440)).Stroke(Paint.Line, L, -1f, true);
                p.Ellipse(side * 26, 21, 5.6f, 5.6f).Fill(H(0xE9DCC5));
            }
        }

        // ---------------------------------------------------------------- hazineler

        private static void Sword(Painter p)
        {
            p.Push().Turn(0.72f);
            Path(p, 0, -56, 11, -42, 9, 14, -9, 14, -11, -42).Solid(H(0xDCEBFF), H(0x8FA9DE), 7f, Paint.Line, L);
            Path(p, 0, -52, 0, 10).Stroke(H(0x6C8BD0), 3f);
            Path(p, -24, 13, 0, 9, 24, 13, 21, 23, 0, 20, -21, 23).Solid(Paint.Turmeric, Paint.TurmericDark, 4f, Paint.Line, 4.4f);
            p.RoundRect(-5.5f, 22, 11, 24, 3).Fill(H(0x8E2C5B)).Stroke(Paint.Line, 4.4f, -1f, true);
            Path(p, 0, 42, 9, 50, 0, 59, -9, 50).Fill(H(0xF56BA3));
            Edge(p, 4.4f);
            p.Pop();
            Star(p, 24, -20, 10, Paint.White);
        }

        private static void Crown(Painter p)
        {
            Path(p, -42, -18, -22, 4, 0, -36, 22, 4, 42, -18, 34, 32, -34, 32).Solid(Paint.Turmeric, Paint.TurmericDark, 11f, Paint.Line, L);
            Path(p, -34, 20, 34, 20).Stroke(Paint.TurmericDark, 3.4f);
            p.Ellipse(0, 6, 8, 9).Fill(Paint.Pomegranate).Stroke(Paint.Line, 3.4f, -1f, true);
            for (int side = -1; side <= 1; side += 2)
            {
                p.Ellipse(side * 20, 13, 5, 5).Fill(Paint.Leaf).Stroke(Paint.Line, 3f, -1f, true);
                p.Ellipse(side * 42, -21, 6, 6).Fill(Paint.TurmericLight).Stroke(Paint.Line, 4f, -1f, true);
            }

            p.Ellipse(0, -40, 7, 7).Fill(Paint.TurmericLight).Stroke(Paint.Line, 4f, -1f, true);
        }

        private static void Egg(Painter p)
        {
            Path(p, 0, -46, -26, -20, -35, 14, -20, 40, 0, 46, 20, 40, 35, 14, 26, -20).Blob().Solid(H(0x3FA866), H(0x1F6A48), 13f, Paint.Line, L);
            foreach ((float x, float y, float r) in new[] { (-10f, -22f, 9f), (12f, -4f, 11f), (-15f, 14f, 10f), (9f, 28f, 8f) })
            {
                Path(p, x - r, y, x, y - (r * 0.8f), x + r, y, x, y + (r * 0.9f)).Blob().Fill(H(0xFFD24A));
            }

            Shine(p, -18, -6, 4.4f, 9f, 0.4f);
        }

        private static void Lamp(Painter p)
        {
            Path(p, 32, -2, 49, -13, 52, 4, 34, 18).Curve().Stroke(Paint.Line, 13f).Stroke(Paint.Turmeric, 5f);
            Path(p, -52, -14, -34, -2, 0, -9, 32, -4, 32, 14, 10, 27, -16, 25, -36, 8).Blob().Solid(Paint.Turmeric, Paint.TurmericDark, 10f, Paint.Line, L);
            Path(p, -16, -9, 0, -26, 16, -9).Solid(H(0xE84A5F), H(0x9C2142), 4f, Paint.Line, 4.4f);
            p.Ellipse(0, -30, 5, 5).Fill(Paint.TurmericLight).Stroke(Paint.Line, 3.6f, -1f, true);
            Path(p, -13, 25, 13, 25, 22, 38, -22, 38).Solid(Paint.Turmeric, Paint.TurmericDark, 5f, Paint.Line, 4.4f);
            Path(p, -52, -18, -58, -30, -46, -36, -52, -48).Curve().Stroke(H(0xE59BF0), 6f, 2f);
        }

        private static void Saz(Painter p)
        {
            p.Push().Turn(0.6f);
            p.RoundRect(-5, -58, 10, 66, 2).Fill(H(0x7A3B22)).Stroke(Paint.Line, 4.4f, -1f, true);
            for (int i = 0; i < 3; i++) Path(p, -11, -53 + (i * 8), 11, -53 + (i * 8)).Stroke(Paint.Line, 4f);
            Path(p, 0, -2, -17, 12, -24, 34, 0, 52, 24, 34, 17, 12).Blob().Solid(H(0xE48B3A), H(0xA44E1E), 9f, Paint.Line, L);
            p.Ellipse(0, 25, 6, 6).Fill(Paint.Line);
            for (int i = -1; i <= 1; i++) Path(p, i * 2.4f, -56, i * 3.4f, 40).Stroke(H(0xFFF0CC), 1.3f);
            Path(p, -9, 40, 9, 40).Stroke(Paint.Line, 4f);
            p.Pop();
        }

        private static void Ewer(Painter p)
        {
            Path(p, 20, -24, 42, -14, 38, 12, 22, 20).Curve().Stroke(Paint.Line, 13f).Stroke(H(0xD9713A), 5f);
            Path(p, -20, 12, -40, -8, -46, -26).Curve().Stroke(Paint.Line, 15f, 11f).Stroke(H(0xE8854A), 7f, 4f);
            Path(p, -10, -32, 10, -32, 14, -12, 28, 14, 20, 38, -20, 38, -28, 14, -14, -12).Blob().Solid(H(0xE8854A), H(0xA8452A), 11f, Paint.Line, L);
            Path(p, -24, 10, -8, 16, 8, 16, 24, 10).Curve().Stroke(H(0xFFD08A), 4f);
            Path(p, -13, -32, 0, -46, 13, -32).Solid(H(0xE8854A), H(0xA8452A), 4f, Paint.Line, 4.4f);
            p.RoundRect(-18, 37, 36, 8, 3).Fill(H(0xA8452A)).Stroke(Paint.Line, 4.4f, -1f, true);
        }

        private static void Pearl(Painter p)
        {
            Path(p, -44, 2, -34, -30, 0, -44, 34, -30, 44, 2, 0, 12).Blob().Solid(H(0xF58CA8), H(0xBE4B78), 9f, Paint.Line, L);
            for (int i = -2; i <= 2; i++) Path(p, i * 7, 6, i * 16, -28 - (6 * (2 - Math.Abs(i)))).Stroke(H(0xBE4B78), 3f);
            Path(p, -44, 12, 0, 4, 44, 12, 30, 36, 0, 43, -30, 36).Blob().Solid(H(0xFFB8C8), H(0xD96A90), 8f, Paint.Line, L);
            p.Ellipse(0, 9, 15, 15).Solid(Paint.White, H(0xD8D2EA), 6f, Paint.Line, 4.4f);
            Shine(p, -5, 4, 4f, 3f);
        }

        private static void Map(Painter p)
        {
            Path(p, -40, -28, -14, -36, 14, -28, 41, -36, 41, 28, 14, 36, -14, 28, -40, 36).Solid(H(0xF7DC9C), H(0xCB9C55), 9f, Paint.Line, L);
            Path(p, -14, -36, -14, 28).Stroke(H(0xCB9C55), 3f);
            Path(p, 14, -28, 14, 36).Stroke(H(0xCB9C55), 3f);
            foreach ((float x, float y) in new[] { (-28f, 20f), (-20f, 8f), (-8f, 2f), (3f, -4f), (12f, -12f) }) p.Ellipse(x, y, 3f, 2.4f).Fill(Paint.Line);
            Path(p, 20, -23, 33, -9).Stroke(Paint.Pomegranate, 6f);
            Path(p, 33, -23, 20, -9).Stroke(Paint.Pomegranate, 6f);
        }

        private static void Compass(Painter p)
        {
            p.Ellipse(0, -42, 8, 8).Stroke(Paint.Line, 10f, -1f, true).Stroke(Paint.Turmeric, 4f, -1f, true);
            p.Ellipse(0, 4, 38, 38).Solid(Paint.Turmeric, Paint.TurmericDark, 9f, Paint.Line, L);
            p.Ellipse(0, 4, 28, 28).Fill(Paint.White).Stroke(Paint.Line, 3.4f, -1f, true);
            p.Push().Move(0, 4).Turn(0.6f);
            Path(p, 0, -23, 7, 0, -7, 0).Fill(Paint.Pomegranate);
            Path(p, 0, 23, 7, 0, -7, 0).Fill(Paint.Navy);
            p.Pop();
            p.Ellipse(0, 4, 3.6f, 3.6f).Fill(Paint.Line);
        }

        // ---------------------------------------------------------------- uğurlar

        private static void EvilEye(Painter p)
        {
            Path(p, 0, -54, 0, -36).Stroke(Paint.Line, 5f);
            p.Ellipse(0, 4, 40, 40).Solid(H(0x2350B8), H(0x15327E), 9f, Paint.Line, L);
            p.Ellipse(0, 4, 26, 26).Fill(Paint.White);
            p.Ellipse(0, 4, 17, 17).Fill(H(0x6FA0F5));
            p.Ellipse(0, 4, 8.5f, 8.5f).Fill(Paint.Line);
            Shine(p, -20, -17, 8f, 5f);
        }

        private static void Teapot(Painter p)
        {
            Path(p, 26, 6, 47, 0, 46, 24, 28, 30).Curve().Stroke(Paint.Line, 12f).Stroke(H(0xE9DCC5), 4f);
            Path(p, -26, 24, -44, 12, -48, 0).Curve().Stroke(Paint.Line, 13f, 10f).Stroke(H(0xE9DCC5), 6f, 4f);
            Path(p, -28, 0, 28, 0, 34, 24, 24, 42, -24, 42, -34, 24).Blob().Solid(H(0xF4ECDD), H(0xB7A6A0), 11f, Paint.Line, L);
            Path(p, -18, -24, 18, -24, 23, -8, 17, 2, -17, 2, -23, -8).Blob().Solid(Paint.Pomegranate, Paint.PomegranateDark, 8f, Paint.Line, L);
            for (int i = -1; i <= 1; i++) p.Ellipse(i * 11, -11, 2.6f, 4f).Fill(Paint.TurmericLight);
            p.Ellipse(0, -32, 6, 6).Fill(Paint.Turmeric).Stroke(Paint.Line, 4f, -1f, true);
        }

        private static void Scales(Painter p)
        {
            Path(p, 0, -38, 0, 32).Stroke(Paint.Line, 13f).Stroke(Paint.Turmeric, 5f);
            p.Push().Move(0, -30).Turn(-0.1f);
            Path(p, -36, 0, 36, 0).Stroke(Paint.Line, 13f).Stroke(Paint.Turmeric, 5f);
            for (int side = -1; side <= 1; side += 2)
            {
                Path(p, (side * 34) - 14, 34, side * 34, 2, (side * 34) + 14, 34).Stroke(Paint.Line, 3f);
                Path(p, (side * 34) - 18, 33, (side * 34) + 18, 33, (side * 34) + 10, 46, (side * 34) - 10, 46).Blob().Solid(Paint.Turmeric, Paint.TurmericDark, 5f, Paint.Line, 4.4f);
            }

            p.Pop();
            Path(p, -20, 32, 20, 32, 27, 44, -27, 44).Solid(H(0x9A4A2A), H(0x6A2C1C), 5f, Paint.Line, L);
        }

        private static void Awning(Painter p)
        {
            Path(p, -28, -8, -28, 44).Stroke(Paint.Line, 10f).Stroke(Paint.WoodLight, 4f);
            Path(p, 28, -8, 28, 44).Stroke(Paint.Line, 10f).Stroke(Paint.WoodLight, 4f);
            for (int i = 0; i < 5; i++)
            {
                Ink color = i % 2 == 0 ? Paint.Pomegranate : Paint.White;
                float x0 = -46 + (i * 18.4f), t0 = -30 + (i * 12f);
                Path(p, t0, -38, t0 + 12, -38, x0 + 18.4f, -4, x0 + 14, 9, x0 + 4, 9, x0, -4).Fill(color);
                Edge(p, 4f);
            }
        }

        private static void Tooth(Painter p)
        {
            Path(p, -30, -26, -10, -38, 0, -33, 10, -38, 30, -26, 32, 2, 21, 40, 9, 38, 0, 14, -9, 38, -21, 40, -32, 2).Blob()
                .Solid(Paint.Turmeric, Paint.TurmericDark, 10f, Paint.Line, L);
            Shine(p, -17, -16, 5f, 9f, 0.4f);
            Star(p, 25, -32, 13, Paint.White);
        }

        private static void Pomegranate(Painter p)
        {
            Path(p, -13, -28, -17, -48, -5, -38, 0, -51, 5, -38, 17, -48, 13, -28).Solid(H(0xE8433F), Paint.PomegranateDark, 5f, Paint.Line, 4.4f);
            p.Ellipse(0, 6, 40, 37).Solid(Paint.Pomegranate, Paint.PomegranateDark, 11f, Paint.Line, L);
            Path(p, 2, -8, 26, -2, 28, 18, 10, 30, -8, 16).Blob().Fill(H(0xFFD9B8));
            Edge(p, 3.4f);
            foreach ((float x, float y) in new[] { (5f, 3f), (15f, 4f), (3f, 14f), (13f, 14f), (22f, 12f), (11f, 23f) })
                p.Ellipse(x, y, 4.4f, 5f).Fill(H(0xE8183F)).Stroke(Paint.PomegranateDark, 1.6f, -1f, true);
            Shine(p, -23, -6, 5f, 10f, 0.4f);
        }

        private static void Drum(Painter p)
        {
            Path(p, -38, -18, 38, -18, 32, 30, -32, 30).Solid(Paint.Pomegranate, Paint.PomegranateDark, 10f, Paint.Line, L);
            for (int i = 0; i < 4; i++) Path(p, -36 + (i * 19), -10, -26 + (i * 17.5f), 26, -17 + (i * 19), -10).Stroke(Paint.TurmericLight, 3.4f);
            p.Ellipse(0, 30, 32, 9).Fill(Paint.PomegranateDark).Stroke(Paint.Line, 4.4f, -1f, true);
            p.Ellipse(0, -18, 39, 13).Fill(H(0xFFE9C2)).Stroke(Paint.Line, L, -1f, true);
            Path(p, 8, -20, 40, -46).Stroke(Paint.Line, 10f).Stroke(Paint.WoodLight, 4f);
            p.Ellipse(8, -20, 7, 6).Fill(Paint.Turmeric).Stroke(Paint.Line, 4f, -1f, true);
        }

        private static void Newspaper(Painter p)
        {
            p.Push().Turn(-0.14f);
            p.RoundRect(-34, -42, 68, 84, 5).Solid(Paint.Paper, Paint.PaperDark, 8f, Paint.Line, L);
            p.RoundRect(-25, -33, 50, 14, 2).Fill(Paint.Pomegranate);
            p.RoundRect(-25, -12, 23, 23, 2).Fill(Paint.Turmeric);
            Path(p, -21, 7, -13, -5, -6, 7).Fill(Paint.Line);
            for (int i = 0; i < 3; i++) Path(p, 5, -9 + (i * 9), 24, -9 + (i * 9)).Stroke(Paint.Soft, 3.4f);
            for (int i = 0; i < 2; i++) Path(p, -24, 20 + (i * 9), i == 0 ? 24 : 6, 20 + (i * 9)).Stroke(Paint.Soft, 3.4f);
            p.Pop();
        }

        private static void Whistle(Painter p)
        {
            Path(p, -4, -14, 44, -14, 44, 4, 22, 5, 18, 26, -4, 36, -28, 24, -30, -2).Solid(H(0xF2C230), H(0xC07A00), 9f, Paint.Line, L);
            p.Ellipse(-6, 10, 12, 12).Fill(Paint.Line);
            p.Ellipse(-3, 13, 6, 6).Fill(Paint.WoodLight);
            Path(p, -28, -4, -44, -20, -30, -42).Curve().Stroke(Paint.Pomegranate, 5f);
            for (int i = 0; i < 3; i++) Path(p, 14 + (i * 13), -25, 18 + (i * 15), -40).Stroke(Paint.Line, 4.4f);
        }

        /// <summary>Dört uçlu parıltı.</summary>
        public static void Star(Painter p, float x, float y, float r, Ink color)
        {
            const float Waist = 0.24f;
            Path(p, x, y - r, x + (r * Waist), y - (r * Waist), x + r, y, x + (r * Waist), y + (r * Waist), x, y + r, x - (r * Waist), y + (r * Waist),
                x - r, y, x - (r * Waist), y - (r * Waist)).Fill(color);
        }
    }
}

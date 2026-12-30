using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Yawa.Town.Core;
using static Yawa.Town.Core.TownPalette;

namespace Yawa.Feed.Core
{
    /// <summary>Hesapların profil yüzleri. Yüz +z'ye bakar, başın ortası (0, 1.3, 0) noktasındadır.</summary>
    public static class Portraits
    {
        private const int WHITE = 0xFFFFFF;
        private const int INK = 0x241A16;
        private const int LIP = 0xB5524A;
        private const int FRAME = 0x2B2B33;
        private const float HEAD_Y = 1.3f;
        private const float HEAD = 0.42f;

        private enum Hair
        {
            Short,
            Side,
            Curly,
            Long,
            Bun,
            Bald,
            Scarf,
            Cap,
        }

        [Flags]
        private enum Extra
        {
            None = 0,
            Glasses = 1,
            Mustache = 2,
            Beard = 4,
            Earrings = 8,
            Headphones = 16,
        }

        private static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["Kaya"] = new Look(0xE3B08A, 0xB9B4AC, 0x6B4A32, Hair.Side, Extra.Glasses | Extra.Mustache),
            ["Yıldız"] = new Look(0xF0C8A2, 0x8A3B22, 0xE05A7A, Hair.Bun, Extra.Earrings),
            ["Demir"] = new Look(0xC98D62, 0x1E1714, 0xF2B01E, Hair.Cap, Extra.Beard),
            ["Akarsu"] = new Look(0xE8B58C, 0x2A1B12, 0x2E9CCB, Hair.Scarf, Extra.None),
            ["Ateş"] = new Look(0xD9A075, 0xD8432B, 0x2B2B33, Hair.Curly, Extra.Headphones),
        };

        private static readonly Look[] PlayerLooks =
        {
            new Look(0xF0C8A2, 0x5B3A1F, 0x58B947, Hair.Short, Extra.None),
            new Look(0xE8B58C, 0x2A1B12, 0xF2B01E, Hair.Long, Extra.Earrings),
            new Look(0xC98D62, 0x17130F, 0xE0503C, Hair.Curly, Extra.Glasses),
            new Look(0xE8B58C, 0x17130F, 0x2E9CCB, Hair.Side, Extra.Beard),
            new Look(0xF0C8A2, 0x2A1B12, 0x9A5BC4, Hair.Scarf, Extra.Glasses),
            new Look(0x9A6240, 0x17130F, 0xF27A2E, Hair.Cap, Extra.None),
        };

        /// <summary>Hesap açarken seçilebilen yüz sayısı.</summary>
        public static int PlayerFaceCount => PlayerLooks.Length;

        public static IEnumerable<string> TraderNames => Looks.Keys;

        public static MeshSketch DrawPlayer(int index) =>
            index >= 0 && index < PlayerLooks.Length ? Draw(PlayerLooks[index]) : throw new ArgumentOutOfRangeException(nameof(index));

        /// <summary>Tanınmayan tüccar da (çevrimiçi oyuncu) adına göre hep aynı yüzü alır.</summary>
        public static MeshSketch DrawTrader(string name) =>
            Draw(Looks.TryGetValue(name, out Look? look) ? look : PlayerLooks[PostWriter.Hash(name) % PlayerLooks.Length]);

        private static MeshSketch Draw(Look look)
        {
            var s = new MeshSketch();
            DrawShoulders(s, look);
            DrawFace(s, look);
            DrawHair(s, look);
            DrawExtras(s, look);
            return s;
        }

        private static void DrawShoulders(MeshSketch s, Look look)
        {
            s.Ball(look.Coat, new Vector3(0.62f, 0.42f, 0.36f), 0f, 0.42f, -0.02f, sides: 22);
            s.Tube(look.Skin, 0.14f, 0.17f, 0.3f, 0f, 0.7f, 0f);
            s.Ball(WHITE, new Vector3(0.22f, 0.07f, 0.2f), 0f, 0.8f, 0.03f);
        }

        private static void DrawFace(MeshSketch s, Look look)
        {
            s.Ball(look.Skin, new Vector3(HEAD, 0.46f, 0.4f), 0f, HEAD_Y, 0f, sides: 26);
            int blush = Blend(look.Skin, 0xE0655A, 0.35f);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Ball(look.Skin, new Vector3(0.07f, 0.11f, 0.08f), side * 0.42f, HEAD_Y - 0.02f, 0f);
                s.Ball(WHITE, new Vector3(0.085f, 0.095f, 0.05f), side * 0.155f, HEAD_Y + 0.04f, 0.345f, side * 0.35f);
                s.Ball(INK, new Vector3(0.05f, 0.062f, 0.04f), side * 0.15f, HEAD_Y + 0.035f, 0.375f, side * 0.35f);
                s.Ball(WHITE, 0.016f, (side * 0.15f) + 0.02f, HEAD_Y + 0.062f, 0.412f, 8);
                s.Box(look.HairColor, 0.16f, 0.035f, 0.05f, side * 0.16f, HEAD_Y + 0.165f, 0.345f, side * 0.35f, 0f, side * 0.1f);
                s.Ball(blush, new Vector3(0.065f, 0.04f, 0.03f), side * 0.245f, HEAD_Y - 0.1f, 0.3f, side * 0.6f);
            }

            s.Ball(Blend(look.Skin, 0xB5603F, 0.15f), new Vector3(0.055f, 0.06f, 0.07f), 0f, HEAD_Y - 0.06f, 0.4f);
            DrawSmile(s);
        }

        private static void DrawSmile(MeshSketch s)
        {
            const int STEPS = 25;
            const float HALF_WIDTH = 0.13f;
            for (int i = 0; i < STEPS; i++)
            {
                float t = ((i / (STEPS - 1f)) * 2f) - 1f;
                s.Ball(LIP, 0.02f, t * HALF_WIDTH, HEAD_Y - 0.235f + (t * t * 0.055f), 0.352f - (t * t * 0.035f), 8);
            }
        }

        private static void DrawHair(MeshSketch s, Look look)
        {
            int color = look.HairColor;
            if (look.Hair != Hair.Scarf && look.Hair != Hair.Bald)
            {
                // Saçın ana kütlesi başın üstünde ve arkasında; alın açık kalır.
                s.Ball(color, new Vector3(0.45f, 0.36f, 0.42f), 0f, HEAD_Y + 0.17f, -0.075f, sides: 22);
            }

            switch (look.Hair)
            {
                case Hair.Short:
                    for (int i = -2; i <= 2; i++)
                    {
                        s.Ball(color, new Vector3(0.12f, 0.1f, 0.11f), i * 0.13f, HEAD_Y + 0.4f - (MathF.Abs(i) * 0.035f), 0.2f);
                    }

                    break;
                case Hair.Side:
                    s.Ball(color, new Vector3(0.3f, 0.12f, 0.16f), 0.1f, HEAD_Y + 0.37f, 0.2f, 0f, 0f, -0.25f);
                    s.Ball(color, new Vector3(0.15f, 0.11f, 0.12f), -0.27f, HEAD_Y + 0.33f, 0.18f);
                    break;
                case Hair.Curly:
                    for (int i = 0; i < 16; i++)
                    {
                        float turn = i * 2.4f, height = 1f - (i / 15f * 0.85f), ring = MathF.Sqrt(1f - (height * height));
                        s.Ball(color, 0.15f, MathF.Sin(turn) * ring * 0.43f, HEAD_Y + 0.16f + (height * 0.36f), (MathF.Cos(turn) * ring * 0.36f) - 0.04f, 10);
                    }

                    break;
                case Hair.Long:
                    foreach (float side in new[] { -1f, 1f })
                    {
                        s.Ball(color, new Vector3(0.14f, 0.48f, 0.2f), side * 0.4f, HEAD_Y - 0.12f, -0.06f, sides: 16);
                        s.Ball(color, new Vector3(0.24f, 0.12f, 0.13f), side * 0.17f, HEAD_Y + 0.36f, 0.2f, 0f, 0f, side * 0.45f);
                    }

                    break;
                case Hair.Bun:
                    s.Ball(color, 0.2f, 0f, HEAD_Y + 0.64f, -0.1f, 18);
                    s.Tube(look.Coat, 0.13f, 0.15f, 0.07f, 0f, HEAD_Y + 0.47f, -0.08f);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        s.Ball(color, new Vector3(0.25f, 0.11f, 0.12f), side * 0.18f, HEAD_Y + 0.36f, 0.19f, 0f, 0f, side * -0.35f);
                        s.Ball(color, new Vector3(0.05f, 0.2f, 0.06f), side * 0.4f, HEAD_Y - 0.02f, 0.12f);
                    }

                    break;
                case Hair.Scarf:
                    int fold = Blend(look.Coat, INK, 0.2f);
                    s.Ball(look.Coat, new Vector3(0.49f, 0.53f, 0.42f), 0f, HEAD_Y + 0.03f, -0.1f, sides: 26);
                    s.Tube(fold, 0.2f, 0.42f, 0.3f, 0f, HEAD_Y - 0.66f, 0f, 22);
                    const int RIM = 44;
                    for (int i = 0; i <= RIM; i++)
                    {
                        // Yüzü çevreleyen kenar; çene altında birleşir.
                        float turn = (i / (float)RIM * 5.6f) - 2.8f;
                        s.Ball(fold, new Vector3(0.06f, 0.06f, 0.07f), MathF.Sin(turn) * 0.385f, HEAD_Y + 0.02f + (MathF.Cos(turn) * 0.42f), 0.17f, sides: 10);
                    }

                    break;
                case Hair.Cap:
                    s.Ball(look.Coat, new Vector3(0.46f, 0.33f, 0.45f), 0f, HEAD_Y + 0.23f, -0.02f, sides: 22);
                    s.Ball(Blend(look.Coat, INK, 0.25f), new Vector3(0.32f, 0.035f, 0.26f), 0f, HEAD_Y + 0.24f, 0.42f, 0f, 0.15f, 0f, 18);
                    s.Ball(WHITE, new Vector3(0.09f, 0.08f, 0.03f), 0f, HEAD_Y + 0.36f, 0.385f, 0f, -0.4f);
                    break;
            }
        }

        private static void DrawExtras(MeshSketch s, Look look)
        {
            if (look.Extras.HasFlag(Extra.Beard))
            {
                s.Ball(look.HairColor, new Vector3(0.36f, 0.22f, 0.3f), 0f, HEAD_Y - 0.29f, 0.09f, sides: 18);
                s.Ball(look.Skin, new Vector3(0.15f, 0.07f, 0.06f), 0f, HEAD_Y - 0.2f, 0.345f);
                DrawSmile(s);
            }

            foreach (float side in new[] { -1f, 1f })
            {
                if (look.Extras.HasFlag(Extra.Mustache))
                {
                    s.Ball(look.HairColor, new Vector3(0.12f, 0.045f, 0.05f), side * 0.09f, HEAD_Y - 0.145f, 0.385f, side * 0.3f, 0f, side * -0.3f);
                }

                if (look.Extras.HasFlag(Extra.Earrings))
                {
                    s.Ball(GOLD, 0.05f, side * 0.45f, HEAD_Y - 0.17f, 0.02f, 12);
                }

                if (look.Extras.HasFlag(Extra.Headphones))
                {
                    s.Tube(0xF4F1EA, 0.14f, 0.14f, 0.12f, side * 0.46f, HEAD_Y - 0.06f, 0f, 18, 0f, 0f, MathF.PI / 2f);
                    s.Tube(0xF2B01E, 0.09f, 0.09f, 0.14f, side * 0.47f, HEAD_Y - 0.07f, 0f, 16, 0f, 0f, MathF.PI / 2f);
                }

                if (look.Extras.HasFlag(Extra.Glasses))
                {
                    DrawLens(s, side);
                }
            }

            if (look.Extras.HasFlag(Extra.Glasses))
            {
                s.Box(FRAME, 0.09f, 0.025f, 0.03f, 0f, HEAD_Y + 0.05f, 0.44f);
            }
        }

        private static void DrawLens(MeshSketch s, float side)
        {
            const int BEADS = 16;
            for (int i = 0; i < BEADS; i++)
            {
                float turn = i / (float)BEADS * MathF.PI * 2f, x = MathF.Cos(turn) * 0.115f;
                s.Ball(FRAME, 0.02f, (side * 0.16f) + x, HEAD_Y + 0.04f + (MathF.Sin(turn) * 0.115f), 0.435f - (MathF.Max(0f, x * side) * 0.45f), 6);
            }
        }

        private static int Blend(int from, int to, float share)
        {
            int Mix(int shift) => (int)Math.Round((((from >> shift) & 0xFF) * (1f - share)) + (((to >> shift) & 0xFF) * share)) << shift;
            return Mix(16) | Mix(8) | Mix(0);
        }

        private sealed class Look
        {
            public Look(int skin, int hairColor, int coat, Hair hair, Extra extras)
            {
                Skin = skin;
                HairColor = hairColor;
                Coat = coat;
                Hair = hair;
                Extras = extras;
            }

            public int Skin { get; }

            public int HairColor { get; }

            public int Coat { get; }

            public Hair Hair { get; }

            public Extra Extras { get; }
        }
    }
}

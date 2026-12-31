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
            Bob,
            Ponytail,
            Kerchief,
            FlatCap,
            Fedora,
            CaptainHat,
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
            Freckles = 32,
            MedicalCoat = 64,
            Tie = 128,
            Apron = 256,
        }

        private static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["Kaya"] = new Look(0xE3B08A, 0xB9B4AC, 0x6B4A32, Hair.Side, Extra.Glasses | Extra.Mustache),
            ["Yıldız"] = new Look(0xF0C8A2, 0x8A3B22, 0xE05A7A, Hair.Bun, Extra.Earrings),
            ["Demir"] = new Look(0xC98D62, 0x1E1714, 0xF2B01E, Hair.Cap, Extra.Beard),
            ["Akarsu"] = new Look(0xE8B58C, 0x2A1B12, 0x2E9CCB, Hair.Scarf, Extra.None),
            ["Ateş"] = new Look(0xD9A075, 0xD8432B, 0x2B2B33, Hair.Curly, Extra.Headphones),
        };

        /// <summary>Kasabalılar. Görünüşleri mesleklerini söyler; hiçbiri oyuncuya sunulmaz.</summary>
        private static readonly Dictionary<string, Look> TownLooks = new Dictionary<string, Look>
        {
            ["Nermin Teyze"] = new Look(0xEFC3A0, 0xD9D5CE, 0xC9474F, Hair.Kerchief, Extra.Glasses | Extra.Apron),
            ["Halil Usta"] = new Look(0xB9794F, 0x8E8A84, 0x3F7A3A, Hair.FlatCap, Extra.Mustache | Extra.Apron),
            ["Öğretmen Selin"] = new Look(0xF0C8A2, 0x9A4B2A, 0x3E6FB0, Hair.Bob, Extra.Freckles),
            ["Muhtar Rıza"] = new Look(0xD9A075, 0x3A2C22, 0x4A4F5C, Hair.Fedora, Extra.Mustache | Extra.Tie),
            ["Eczacı Ece"] = new Look(0xA86F4A, 0x201713, 0xF4F1EA, Hair.Ponytail, Extra.MedicalCoat),
            ["Fırıncı Yusuf"] = new Look(0xEFC3A0, 0x4A2E1C, 0xE8A93A, Hair.Curly, Extra.Apron | Extra.Freckles),
            ["Kaptan Cemal"] = new Look(0xD79A6E, 0xEDEAE3, 0x24365C, Hair.CaptainHat, Extra.Beard),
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

        /// <summary>Sipariş veren ve hayali olan kasabalılar.</summary>
        public static IEnumerable<string> TownspeopleNames => TownLooks.Keys;

        public static MeshSketch DrawTownsperson(string name) =>
            TownLooks.TryGetValue(name, out Look? look) ? Draw(look) : throw new ArgumentException($"Yüzü çizilmemiş kasabalı: {name}", nameof(name));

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
            if (look.Extras.HasFlag(Extra.Tie))
            {
                s.Box(0xC23A32, 0.09f, 0.2f, 0.05f, 0f, 0.55f, 0.3f, 0f, -0.35f);
                s.Ball(0xC23A32, new Vector3(0.06f, 0.05f, 0.05f), 0f, 0.76f, 0.24f);
            }

            if (look.Extras.HasFlag(Extra.Apron))
            {
                s.Ball(0xF6EBD2, new Vector3(0.36f, 0.34f, 0.32f), 0f, 0.4f, 0.05f, sides: 20);
            }

            if (look.Extras.HasFlag(Extra.MedicalCoat))
            {
                s.Ball(0x3D9B6A, new Vector3(0.15f, 0.22f, 0.1f), 0f, 0.6f, 0.2f, 0f, -0.45f, 0f, 16);
                s.Box(0x2F9E5B, 0.12f, 0.035f, 0.03f, 0.33f, 0.59f, 0.26f, 0.5f, -0.4f);
                s.Box(0x2F9E5B, 0.035f, 0.12f, 0.03f, 0.33f, 0.55f, 0.27f, 0.5f, -0.4f);
            }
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
            if (look.Hair != Hair.Scarf && look.Hair != Hair.Kerchief && look.Hair != Hair.Bald)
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
                case Hair.Bob:
                    foreach (float side in new[] { -1f, 1f })
                    {
                        s.Ball(color, new Vector3(0.15f, 0.31f, 0.27f), side * 0.38f, HEAD_Y - 0.03f, -0.02f, sides: 18);
                    }

                    // Düz perçem: yüzü diğer uzun saçlılardan ilk bakışta ayırır.
                    s.Ball(color, new Vector3(0.36f, 0.13f, 0.14f), 0f, HEAD_Y + 0.31f, 0.24f, sides: 18);
                    s.Tube(0xFFC800, 0.022f, 0.022f, 0.34f, 0.42f, HEAD_Y + 0.02f, 0.2f, 8, 0f, 1.2f);
                    break;
                case Hair.Ponytail:
                    s.Ball(color, new Vector3(0.4f, 0.14f, 0.18f), 0f, HEAD_Y + 0.36f, 0.12f, sides: 18);
                    s.Ball(0xE05A7A, 0.09f, 0.3f, HEAD_Y + 0.42f, -0.22f, 14);
                    s.Ball(color, new Vector3(0.17f, 0.42f, 0.17f), 0.5f, HEAD_Y + 0.12f, -0.24f, 0f, 0f, 0.25f, 18);
                    break;
                case Hair.Kerchief:
                    // Alında kır saç görünür, yazma arkaya bağlanır; genç başörtülülerden böyle ayrılır.
                    s.Ball(color, new Vector3(0.44f, 0.3f, 0.36f), 0f, HEAD_Y + 0.17f, 0.005f, sides: 22);
                    s.Ball(look.Coat, new Vector3(0.48f, 0.42f, 0.44f), 0f, HEAD_Y + 0.17f, -0.13f, sides: 24);
                    for (int i = 0; i < 9; i++)
                    {
                        float turn = -1.2f + (i * 0.3f);
                        s.Ball(WHITE, 0.03f, MathF.Sin(turn) * 0.43f, HEAD_Y + 0.17f + (MathF.Cos(turn) * 0.38f), 0.1f, 8);
                    }

                    s.Ball(look.Coat, new Vector3(0.1f, 0.05f, 0.05f), 0f, HEAD_Y - 0.5f, 0.24f);
                    break;
                case Hair.FlatCap:
                    s.Ball(0x6B5038, new Vector3(0.5f, 0.17f, 0.5f), 0f, HEAD_Y + 0.36f, 0.01f, 0f, 0.14f, 0f, 24);
                    s.Ball(0x54402E, new Vector3(0.33f, 0.045f, 0.22f), 0f, HEAD_Y + 0.29f, 0.4f, 0f, 0.2f, 0f, 18);
                    break;
                case Hair.Fedora:
                    int felt = 0x5C6470;
                    s.Tube(felt, 0.62f, 0.62f, 0.05f, 0f, HEAD_Y + 0.27f, 0f, 30);
                    s.Tube(0x23262E, 0.41f, 0.43f, 0.1f, 0f, HEAD_Y + 0.31f, 0f, 26);
                    s.Tube(felt, 0.33f, 0.41f, 0.26f, 0f, HEAD_Y + 0.4f, 0f, 26);
                    break;
                case Hair.CaptainHat:
                    s.Tube(0x1E2A44, 0.45f, 0.44f, 0.13f, 0f, HEAD_Y + 0.27f, 0f, 26);
                    s.Ball(WHITE, new Vector3(0.53f, 0.15f, 0.51f), 0f, HEAD_Y + 0.47f, -0.01f, sides: 26);
                    s.Ball(0x151B2C, new Vector3(0.32f, 0.04f, 0.2f), 0f, HEAD_Y + 0.27f, 0.42f, 0f, 0.25f, 0f, 18);
                    s.Ball(GOLD, new Vector3(0.08f, 0.08f, 0.03f), 0f, HEAD_Y + 0.38f, 0.45f);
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

                if (look.Extras.HasFlag(Extra.Freckles))
                {
                    int freckle = Blend(look.Skin, 0x9A4B2A, 0.55f);
                    s.Ball(freckle, 0.011f, side * 0.2f, HEAD_Y - 0.07f, 0.35f, 6);
                    s.Ball(freckle, 0.011f, side * 0.245f, HEAD_Y - 0.055f, 0.325f, 6);
                    s.Ball(freckle, 0.011f, side * 0.235f, HEAD_Y - 0.1f, 0.335f, 6);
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

        /// <summary>Kesintisiz çerçeve ve kulağa uzanan sap.</summary>
        private static void DrawLens(MeshSketch s, float side)
        {
            const float TILT = 0.3f;
            s.Ring(FRAME, 0.112f, 0.017f, side * 0.165f, HEAD_Y + 0.04f, 0.425f, side * TILT);
            s.Box(FRAME, 0.025f, 0.03f, 0.36f, side * 0.35f, HEAD_Y + 0.05f, 0.2f, side * -0.42f);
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

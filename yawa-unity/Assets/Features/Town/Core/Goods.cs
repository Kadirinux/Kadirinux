using System;
using System.Collections.Generic;
using System.Numerics;
using static Yawa.Town.Core.TownPalette;

namespace Yawa.Town.Core
{
    /// <summary>Satılan mallar: raflarda, depoda, pencerelerde ve Bağla Sat tahtasında aynı modeller durur. Yaklaşık 1 metrelik.</summary>
    internal static class Goods
    {
        // Elmanın yandan görünüşü: altta küçük girinti, ortanın üstünde en geniş yer, tepede sapın oturduğu çukur.
        private static readonly Vector2[] AppleOutline = SmoothOutline(
            (0f, 0.07f), (0.1f, 0.02f), (0.24f, 0.03f), (0.38f, 0.17f), (0.485f, 0.4f), (0.5f, 0.6f), (0.42f, 0.79f), (0.27f, 0.87f), (0.13f, 0.84f), (0f, 0.74f));

        public static void DrawApple(MeshSketch s)
        {
            Vector3 light = Vector3.Normalize(new Vector3(-0.45f, 0.62f, 0.65f));
            s.Lathe(
                (normal, height) =>
                {
                    // Parlama yapıştırma bir leke değil, ışığa bakan yüzde yumuşakça açılan renktir.
                    float shine = MathF.Pow(MathF.Max(0f, Vector3.Dot(normal, light)), 9f) * 0.42f;
                    float stem = height > 0.6f ? Math.Clamp((normal.Y - 0.72f) * 2.4f, 0f, 0.65f) : 0f;
                    return Mix(Mix(APPLE, APPLE_GREEN, stem), 0xFFC9A8, shine);
                },
                AppleOutline,
                0f,
                0f,
                0f,
                36);
            s.Tube(BARK, 0.04f, 0.028f, 0.3f, 0.02f, 0.76f, 0f, 8, 0f, 0f, -0.18f);
            s.Ball(LEAF_LIGHT, new Vector3(0.2f, 0.028f, 0.095f), 0.23f, 1.03f, 0.02f, 0.25f, 0f, 0.32f, 14);
        }

        /// <summary>Az sayıda noktadan geçen yumuşak çizgi; köşeli görünmesin diye aralar doldurulur.</summary>
        private static Vector2[] SmoothOutline(params (float Radius, float Height)[] points)
        {
            const int STEPS = 4;
            var result = new List<Vector2>();
            Vector2 Get(int index) => new Vector2(points[Math.Clamp(index, 0, points.Length - 1)].Radius, points[Math.Clamp(index, 0, points.Length - 1)].Height);
            for (int i = 0; i < points.Length - 1; i++)
            {
                for (int step = 0; step < STEPS; step++)
                {
                    result.Add(CatmullRom(Get(i - 1), Get(i), Get(i + 1), Get(i + 2), step / (float)STEPS));
                }
            }

            result.Add(Get(points.Length - 1));
            return result.ToArray();
        }

        private static Vector2 CatmullRom(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) =>
            0.5f * ((2f * b) + ((c - a) * t) + (((2f * a) - (5f * b) + (4f * c) - d) * t * t) + (((3f * b) - a - (3f * c) + d) * t * t * t));

        private static int Mix(int from, int to, float share)
        {
            int Channel(int shift) => (int)MathF.Round(((from >> shift) & 0xFF) + ((((to >> shift) & 0xFF) - ((from >> shift) & 0xFF)) * share)) << shift;
            return Channel(16) | Channel(8) | Channel(0);
        }

        public static void DrawBread(MeshSketch s)
        {
            const float ANGLE = -0.45f;
            s.Ball(CRUST, new Vector3(0.75f, 0.33f, 0.36f), 0f, 0.33f, 0f, ANGLE, sides: 20);
            for (int i = -1; i <= 1; i++)
            {
                float along = i * 0.34f;
                s.Ball(CRUMB, new Vector3(0.07f, 0.05f, 0.24f), along * MathF.Cos(ANGLE), 0.62f - (MathF.Abs(i) * 0.05f), -along * MathF.Sin(ANGLE), ANGLE + 0.5f, 0f, -i * 0.25f, 10);
            }
        }

        public static void DrawPhone(MeshSketch s)
        {
            const float TILT = -0.2f;
            s.Box(DARK, 0.62f, 1.15f, 0.12f, 0f, 0f, 0f, 0f, TILT);
            s.Box(BEAK, 0.53f, 0.95f, 0.05f, 0f, 0.1f, 0.055f, 0f, TILT);
            for (int i = 0; i < 6; i++)
            {
                s.Box(WHITE, 0.12f, 0.12f, 0.04f, -0.165f + (i % 3 * 0.165f), 0.36f + (i / 3 * 0.2f), 0.125f - (i / 3 * 0.04f), 0f, TILT);
            }

            s.Box(DARK, 0.5f, 0.05f, 0.4f, 0f, 0f, -0.2f);
        }

        public static void DrawComputer(MeshSketch s)
        {
            s.Box(METAL, 1.15f, 0.07f, 0.75f, 0f, 0f, 0.25f);
            s.Box(DARK, 1f, 0.03f, 0.4f, 0f, 0.07f, 0.18f);
            const float TILT = -0.2f;
            s.Box(METAL, 1.15f, 0.8f, 0.07f, 0f, 0.05f, -0.2f, 0f, TILT);
            s.Box(BLUE, 1.02f, 0.66f, 0.05f, 0f, 0.12f, -0.165f, 0f, TILT);
            for (int i = 0; i < 3; i++)
            {
                s.Box(LAMP, 0.16f, 0.14f + (i * 0.13f), 0.03f, -0.28f + (i * 0.26f), 0.2f, -0.12f, 0f, TILT);
            }
        }

        public static void DrawGold(MeshSketch s)
        {
            DrawBar(s, -0.31f, 0f, 0f);
            DrawBar(s, 0.31f, 0f, 0f);
            DrawBar(s, 0f, 0.27f, 0f);
        }

        public static void DrawCarGood(MeshSketch s) => DrawCar(s, RED, 0f, 0f, 0f, 0.35f, 0.72f);

        public static void DrawDiamondSword(MeshSketch s)
        {
            s.Tube(STONE, 0.42f, 0.5f, 0.2f, 0f, 0f, 0f, 16);
            s.Box(DIAMOND, 0.2f, 0.95f, 0.07f, 0f, 0.62f, 0f);
            s.Tube(DIAMOND, 0f, 0.13f, 0.24f, 0f, 1.57f, 0f, 4);
            s.Box(WHITE, 0.05f, 0.9f, 0.09f, 0f, 0.62f, 0f);
            s.Box(GOLD, 0.56f, 0.1f, 0.16f, 0f, 0.54f, 0f);
            s.Tube(PURPLE, 0.06f, 0.06f, 0.34f, 0f, 0.2f, 0f, 8);
        }

        public static void DrawCrown(MeshSketch s)
        {
            const int POINTS = 8;
            const float RADIUS = 0.48f;
            s.Tube(PURPLE, 0.5f, 0.52f, 0.14f, 0f, 0f, 0f, 20);
            s.Tube(GOLD, 0.5f, 0.46f, 0.32f, 0f, 0.14f, 0f, 24);
            s.Ball(RED, new Vector3(0.42f, 0.3f, 0.42f), 0f, 0.46f, 0f);
            for (int i = 0; i < POINTS; i++)
            {
                float angle = i * MathF.PI * 2f / POINTS, x = MathF.Sin(angle) * RADIUS, z = MathF.Cos(angle) * RADIUS;
                s.Tube(GOLD, 0f, 0.15f, 0.4f, x, 0.44f, z, 6);
                s.Ball(GOLD_LIGHT, 0.07f, x, 0.86f, z, 8);
                s.Ball(i % 2 == 0 ? RED : DIAMOND, 0.07f, x * 1.03f, 0.3f, z * 1.03f, 8);
            }
        }

        public static void DrawDragonEgg(MeshSketch s)
        {
            s.Tube(CRUST_DARK, 0.52f, 0.36f, 0.24f, 0f, 0f, 0f, 14);
            s.Tube(CRUMB, 0.46f, 0.46f, 0.04f, 0f, 0.22f, 0f, 14);
            s.Ball(DRAGON, new Vector3(0.42f, 0.58f, 0.42f), 0f, 0.72f, 0f, sides: 22);
            for (int row = 0; row < 4; row++)
            {
                for (int i = 0; i < 7; i++)
                {
                    float height = -0.18f + (row * 0.17f), angle = (i + (row % 2 * 0.5f)) * MathF.PI * 2f / 7f;
                    float ring = MathF.Sqrt(1f - (height * height / 0.3364f)) * 0.42f;
                    s.Ball(DRAGON_LIGHT, new Vector3(0.1f, 0.09f, 0.05f), MathF.Sin(angle) * ring, 0.72f + height, MathF.Cos(angle) * ring, angle, sides: 8);
                }
            }
        }

        /// <summary>Tüccarların kendi markası: mühürlü paket.</summary>
        public static void DrawBrandBox(MeshSketch s)
        {
            s.Box(PURPLE, 0.95f, 0.72f, 0.75f, 0f, 0f, 0f);
            s.Box(CREAM, 0.16f, 0.74f, 0.77f, 0f, 0f, 0f);
            s.Box(CREAM, 0.97f, 0.74f, 0.14f, 0f, 0f, 0f);
            s.Ball(CREAM, new Vector3(0.2f, 0.1f, 0.12f), -0.16f, 0.82f, 0f, 0f, 0f, 0.4f, 10);
            s.Ball(CREAM, new Vector3(0.2f, 0.1f, 0.12f), 0.16f, 0.82f, 0f, 0f, 0f, -0.4f, 10);
            s.Tube(RED, 0.17f, 0.17f, 0.05f, 0f, 0.34f, 0.4f, 14, 0f, MathF.PI / 2f);
        }

        /// <summary>Bağla Sat'ta uzun zincirin bıraktığı, her mala uyan sandık.</summary>
        public static void DrawChest(MeshSketch s)
        {
            s.Box(WOOD_DARK, 1.05f, 0.5f, 0.72f, 0f, 0f, 0f);
            s.Tube(WOOD, 0.36f, 0.36f, 1.05f, 0f, -0.02f, 0f, 16, 0f, 0f, MathF.PI / 2f);
            foreach (float x in new[] { -0.36f, 0.36f })
            {
                s.Box(GOLD, 0.1f, 0.52f, 0.75f, x, 0f, 0f);
                s.Tube(GOLD, 0.375f, 0.375f, 0.1f, x, 0.455f, 0f, 16, 0f, 0f, MathF.PI / 2f);
            }

            s.Box(GOLD_LIGHT, 0.22f, 0.26f, 0.08f, 0f, 0.34f, 0.38f);
        }

        public static void DrawCar(MeshSketch s, int color, float x, float y, float z, float turn, float scale = 1f)
        {
            float sin = MathF.Sin(turn), cos = MathF.Cos(turn);
            (float X, float Z) Put(float along, float across) =>
                (x + (((along * cos) + (across * sin)) * scale), z + (((across * cos) - (along * sin)) * scale));

            s.Box(color, 1.9f * scale, 0.36f * scale, 0.85f * scale, x, y + (0.16f * scale), z, turn);
            (float cabinX, float cabinZ) = Put(-0.08f, 0f);
            s.Box(DARK, 1.05f * scale, 0.3f * scale, 0.76f * scale, cabinX, y + (0.52f * scale), cabinZ, turn);
            s.Box(color, 0.85f * scale, 0.07f * scale, 0.78f * scale, cabinX, y + (0.82f * scale), cabinZ, turn);
            foreach (float across in new[] { -0.42f, 0.42f })
            {
                foreach (float along in new[] { -0.58f, 0.58f })
                {
                    (float wheelX, float wheelZ) = Put(along, across);
                    s.Tube(BLACK, 0.2f * scale, 0.2f * scale, 0.12f * scale, wheelX, y + (0.14f * scale), wheelZ, 14, turn, MathF.PI / 2f);
                    s.Tube(METAL, 0.1f * scale, 0.1f * scale, 0.14f * scale, wheelX, y + (0.13f * scale), wheelZ, 10, turn, MathF.PI / 2f);
                }

                (float lampX, float lampZ) = Put(0.95f, across * 0.67f);
                s.Box(LAMP, 0.05f * scale, 0.12f * scale, 0.18f * scale, lampX, y + (0.3f * scale), lampZ, turn);
            }
        }

        private static void DrawBar(MeshSketch s, float x, float y, float z)
        {
            s.Box(GOLD_LIGHT, 0.56f, 0.12f, 0.95f, x, y, z);
            s.Box(GOLD_LIGHT, 0.5f, 0.1f, 0.87f, x, y + 0.11f, z);
            s.Box(LAMP, 0.42f, 0.06f, 0.78f, x, y + 0.2f, z);
        }
    }
}

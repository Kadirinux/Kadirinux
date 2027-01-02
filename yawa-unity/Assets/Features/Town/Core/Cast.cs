using System;
using System.Numerics;
using static Yawa.Town.Core.TownPalette;

namespace Yawa.Town.Core
{
    /// <summary>Eşlikçilerin çarşıdaki hali. Yüzleri +z'ye bakar, boyları yaklaşık 1,6 metre.</summary>
    internal static class Cast
    {
        public static void DrawTombik(MeshSketch s)
        {
            DrawFeet(s, PINK, 0.26f);
            s.Ball(FUR, new Vector3(0.56f, 0.52f, 0.5f), 0f, 0.56f, 0f);
            s.Ball(GREEN, new Vector3(0.45f, 0.4f, 0.2f), 0f, 0.5f, 0.36f);
            s.Ball(GOLD, new Vector3(0.24f, 0.16f, 0.08f), 0f, 0.42f, 0.54f, sides: 12);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Ball(FUR, new Vector3(0.13f, 0.26f, 0.13f), side * 0.54f, 0.66f, 0.18f, 0f, -0.5f, side * 0.5f, 10);
                s.Ball(FUR, new Vector3(0.17f, 0.17f, 0.08f), side * 0.36f, 1.62f, -0.05f, sides: 12);
                s.Ball(PINK, new Vector3(0.1f, 0.1f, 0.05f), side * 0.36f, 1.62f, 0.02f, sides: 10);
                s.Ball(CREAM, new Vector3(0.23f, 0.19f, 0.2f), side * 0.2f, 1.13f, 0.33f, sides: 12);
                s.Ball(PINK, new Vector3(0.09f, 0.06f, 0.04f), side * 0.37f, 1.17f, 0.45f, side * 0.6f, sides: 8);
            }

            s.Ball(FUR, new Vector3(0.52f, 0.44f, 0.44f), 0f, 1.26f, 0f);
            DrawEyes(s, 0.21f, 1.37f, 0.385f, 0.075f);
            s.Ball(PINK, new Vector3(0.06f, 0.045f, 0.04f), 0f, 1.25f, 0.5f, sides: 8);
            s.Box(WHITE, 0.09f, 0.09f, 0.04f, 0f, 1.01f, 0.49f);
        }

        public static void DrawTelas(MeshSketch s)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                s.Tube(BEAK, 0.035f, 0.035f, 0.32f, side * 0.15f, 0.04f, 0f, 6);
                s.Box(BEAK, 0.2f, 0.05f, 0.28f, side * 0.15f, 0f, 0.07f);
                s.Ball(FEATHER, new Vector3(0.1f, 0.36f, 0.26f), side * 0.4f, 0.72f, -0.06f, 0f, 0.35f, side * 0.25f, 12);
            }

            s.Ball(WHITE, new Vector3(0.4f, 0.46f, 0.4f), 0f, 0.74f, 0f);
            s.Box(BARK, 0.07f, 0.8f, 0.86f, 0f, 0.38f, 0f, 0f, 0f, 0.65f);
            s.Box(BARK, 0.36f, 0.28f, 0.14f, 0.4f, 0.32f, 0.22f, 0.4f);
            s.Ball(WHITE, 0.33f, 0f, 1.32f, 0.04f);
            s.Tube(BEAK, 0.02f, 0.11f, 0.36f, 0f, 1.1f, 0.47f, 10, 0f, 1.75f);
            DrawEyes(s, 0.15f, 1.4f, 0.31f, 0.075f);
            s.Tube(BLUE, 0.36f, 0.32f, 0.17f, 0f, 1.53f, 0f, 18);
            s.Box(DARK, 0.48f, 0.04f, 0.24f, 0f, 1.52f, 0.34f, 0f, 0.12f);
            s.Tube(GOLD, 0.07f, 0.07f, 0.04f, 0f, 1.58f, 0.35f, 10, 0f, MathF.PI / 2f);
        }

        public static void DrawHesna(MeshSketch s)
        {
            DrawFeet(s, TURTLE, 0.24f);
            s.Ball(SHELL, new Vector3(0.6f, 0.6f, 0.42f), 0f, 0.68f, -0.16f, sides: 16);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * MathF.PI / 3f;
                s.Ball(SHELL_LIGHT, new Vector3(0.17f, 0.17f, 0.08f), MathF.Sin(angle) * 0.36f, 0.7f + (MathF.Cos(angle) * 0.36f), -0.44f, sides: 8);
            }

            s.Ball(CRUMB, new Vector3(0.42f, 0.48f, 0.3f), 0f, 0.62f, 0.12f);
            s.Ball(PURPLE, new Vector3(0.5f, 0.17f, 0.42f), 0f, 1f, 0.02f);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Ball(TURTLE, new Vector3(0.12f, 0.25f, 0.12f), side * 0.46f, 0.66f, 0.24f, 0f, -0.7f, side * 0.3f, 10);
                s.Tube(DARK, 0.14f, 0.14f, 0.03f, side * 0.16f, 1.38f, 0.33f, 16, 0f, MathF.PI / 2f);
                s.Tube(WHITE, 0.115f, 0.115f, 0.035f, side * 0.16f, 1.38f, 0.335f, 16, 0f, MathF.PI / 2f);
            }

            s.Ball(TURTLE, new Vector3(0.36f, 0.34f, 0.34f), 0f, 1.36f, 0.02f);
            DrawEyes(s, 0.16f, 1.395f, 0.355f, 0.05f);
            s.Ball(FEATHER, new Vector3(0.3f, 0.16f, 0.28f), 0f, 1.62f, -0.06f, sides: 12);
            s.Ball(FEATHER, 0.14f, 0f, 1.76f, -0.14f, 10);
            s.Box(RED, 0.5f, 0.36f, 0.09f, 0f, 0.4f, 0.47f, 0f, -0.3f);
            s.Box(CREAM, 0.44f, 0.3f, 0.05f, 0f, 0.43f, 0.52f, 0f, -0.3f);
        }

        public static void DrawFiyaka(MeshSketch s)
        {
            DrawFeet(s, DARK, 0.19f);
            s.Ball(FOX, new Vector3(0.2f, 0.42f, 0.2f), 0.42f, 0.56f, -0.36f, 0f, -0.3f, -0.7f, 12);
            s.Ball(WHITE, new Vector3(0.15f, 0.18f, 0.15f), 0.64f, 0.84f, -0.45f, 0f, -0.3f, -0.7f, 10);
            s.Ball(FOX, new Vector3(0.36f, 0.5f, 0.32f), 0f, 0.62f, 0f);
            s.Ball(BLUE, new Vector3(0.385f, 0.36f, 0.34f), 0f, 0.56f, 0f);
            s.Ball(WHITE, new Vector3(0.17f, 0.3f, 0.12f), 0f, 0.78f, 0.24f, sides: 12);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Ball(FOX, new Vector3(0.1f, 0.27f, 0.1f), side * 0.4f, 0.7f, 0.1f, 0f, -0.4f, side * 0.45f, 10);
                s.Tube(FOX, 0f, 0.17f, 0.4f, side * 0.25f, 1.55f, -0.02f, 4, 0f, 0f, -side * 0.2f);
                s.Tube(DARK, 0f, 0.09f, 0.22f, side * 0.255f, 1.6f, 0.05f, 4, 0f, 0f, -side * 0.2f);
                s.Tube(RED, 0f, 0.1f, 0.18f, side * 0.1f, 0.95f, 0.36f, 8, 0f, 0f, side * MathF.PI / 2f);
                s.Ball(WHITE, new Vector3(0.18f, 0.13f, 0.12f), side * 0.2f, 1.22f, 0.24f, sides: 10);
            }

            s.Ball(FOX, new Vector3(0.42f, 0.35f, 0.36f), 0f, 1.35f, 0f);
            s.Ball(WHITE, new Vector3(0.14f, 0.11f, 0.24f), 0f, 1.24f, 0.36f, sides: 12);
            s.Ball(BLACK, 0.055f, 0f, 1.28f, 0.6f, 8);
            DrawEyes(s, 0.17f, 1.42f, 0.31f, 0.065f);
        }

        /// <summary>Sokaktaki insanın rengi kişiye göre değişen parçası.</summary>
        public static void DrawPersonBody(MeshSketch s)
        {
            s.Tube(WHITE, 0.15f, 0.22f, 0.5f, 0f, 0.1f, 0f, 10);
            s.Ball(WHITE, new Vector3(0.2f, 0.2f, 0.17f), 0f, 0.62f, 0f, sides: 10);
        }

        public static void DrawPersonHead(MeshSketch s) => s.Ball(WHITE, 0.17f, 0f, 0.96f, 0f, 10);

        public static void DrawPersonHair(MeshSketch s) => s.Ball(WHITE, new Vector3(0.19f, 0.15f, 0.18f), 0f, 1.03f, -0.035f, sides: 10);

        private static void DrawFeet(MeshSketch s, int color, float spread)
        {
            s.Ball(color, new Vector3(0.16f, 0.09f, 0.22f), -spread, 0.09f, 0.1f, sides: 10);
            s.Ball(color, new Vector3(0.16f, 0.09f, 0.22f), spread, 0.09f, 0.1f, sides: 10);
        }

        private static void DrawEyes(MeshSketch s, float spread, float y, float z, float size)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                s.Ball(BLACK, new Vector3(size, size * 1.25f, size * 0.6f), side * spread, y, z, side * 0.4f, sides: 10);
                s.Ball(WHITE, size * 0.35f, (side * spread) + (size * 0.25f), y + (size * 0.5f), z + (size * 0.55f), 6);
            }
        }
    }
}

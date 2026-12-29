using System;
using static Yawa.Town.Core.TownPalette;

namespace Yawa.Town.Core
{
    /// <summary>Her temel ürünün satıldığı dükkân. Önü +z yönüne, sokağa bakar.</summary>
    internal static class Buildings
    {
        public static void DrawGreengrocer(MeshSketch s)
        {
            s.Box(WOOD_LIGHT, 5f, 0.12f, 4.6f, 0f, 0f, 0f);
            foreach (float x in new[] { -2f, 2f })
            {
                s.Box(WOOD_DARK, 0.16f, 2.3f, 0.16f, x, 0f, -0.8f);
                s.Box(WOOD_DARK, 0.16f, 2.3f, 0.16f, x, 0f, 1.2f);
            }

            s.Awning(RED, CREAM, 4.8f, 2.7f, 0f, 2.3f, 0.3f);
            s.Box(WOOD_DARK, 4.2f, 0.9f, 0.9f, 0f, 0.1f, 0.7f);
            for (int i = 0; i < 4; i++)
            {
                s.Box(WOOD, 0.94f, 0.28f, 0.8f, -1.55f + (i * 1.03f), 1f, 0.75f, 0f, 0.25f);
                for (int k = 0; k < 9; k++)
                {
                    int row = k / 3;
                    s.Ball(i % 3 == 1 ? APPLE_GREEN : APPLE, 0.14f, -1.82f + (i * 1.03f) + (k % 3 * 0.27f), 1.36f - (row * 0.06f), 0.5f + (row * 0.25f), 8);
                }
            }

            DrawAppleTree(s, -1.6f, -2f);
            DrawAppleTree(s, 1.5f, -1.8f);
        }

        public static void DrawBakery(MeshSketch s)
        {
            s.Box(SAND, 4.2f, 2.6f, 3.2f, 0f, 0f, -0.4f);
            s.Box(0xA9784A, 4.3f, 0.35f, 3.3f, 0f, 0f, -0.4f);
            s.Roof(TILE, TILE_DARK, 4.9f, 3.9f, 1.7f, 0f, 2.6f, -0.4f);
            s.Box(BRICK, 0.75f, 2f, 0.75f, 1.2f, 2.9f, -1f);
            s.Box(BRICK_DARK, 0.92f, 0.2f, 0.92f, 1.2f, 4.9f, -1f);
            s.Box(DOOR, 0.95f, 1.8f, 0.1f, -1.2f, 0f, 1.23f);
            s.Box(CREAM, 1.9f, 1.25f, 0.08f, 0.75f, 0.7f, 1.22f);
            s.Box(LAMP, 1.7f, 1.05f, 0.1f, 0.75f, 0.8f, 1.23f);
            for (int i = 0; i < 4; i++)
            {
                s.Ball(CRUST, new System.Numerics.Vector3(0.2f, 0.13f, 0.2f), 0.15f + (i * 0.4f), 1.02f, 1.3f, sides: 8);
            }

            s.Awning(YELLOW, CREAM, 4.1f, 1f, 0f, 2.15f, 1.65f);
            s.Ball(CRUST, new System.Numerics.Vector3(0.75f, 0.26f, 0.26f), 0f, 2.95f, 1.75f, roll: 0.25f);
        }

        public static void DrawPhoneShop(MeshSketch s)
        {
            s.Box(CREAM, 4f, 3f, 3.2f, 0f, 0f, -0.4f);
            s.Box(BLUE, 4.2f, 0.5f, 3.4f, 0f, 3f, -0.4f);
            s.Box(DARK, 3.5f, 1.9f, 0.1f, 0f, 0.3f, 1.2f);
            s.Box(GLASS, 3.3f, 1.7f, 0.12f, 0f, 0.4f, 1.21f);
            s.Box(DARK, 0.08f, 1.7f, 0.16f, -0.55f, 0.4f, 1.21f);
            s.Box(DARK, 0.08f, 1.7f, 0.16f, 0.55f, 0.4f, 1.21f);
            const float TILT = -0.12f;
            s.Box(DARK, 1.35f, 2.5f, 0.28f, 0f, 3.5f, 0.1f, 0f, TILT);
            s.Box(BEAK, 1.15f, 2.05f, 0.1f, 0f, 3.75f, 0.22f, 0f, TILT);
            for (int i = 0; i < 6; i++)
            {
                s.Box(WHITE, 0.24f, 0.24f, 0.05f, -0.36f + (i % 3 * 0.36f), 4f + (i / 3 * 0.42f), 0.3f, 0f, TILT);
            }

            s.Box(WHITE, 0.8f, 0.18f, 0.05f, 0f, 5.05f, 0.17f, 0f, TILT);
            s.Box(METAL, 0.7f, 0.45f, 0.7f, -1.4f, 3.5f, -1.2f);
            s.Box(METAL, 0.7f, 0.45f, 0.7f, 1.5f, 3.5f, -1.2f);
        }

        public static void DrawOffice(MeshSketch s)
        {
            const int FLOORS = 6;
            s.Box(GLASS_DARK, 3.6f, 6.2f, 3f, 0f, 0f, -0.4f);
            for (int floor = 0; floor < FLOORS; floor++)
            {
                s.Box(CONCRETE, 3.72f, 0.16f, 3.12f, 0f, 0.95f + (floor * 1.02f), -0.4f);
                for (int window = 0; window < 4; window++)
                {
                    // Bazı ofislerin ışığı yanık; düzenli dizilim sahte durur.
                    if (((floor * 3) + (window * 5)) % 7 < 3)
                    {
                        s.Box(LAMP, 0.72f, 0.6f, 0.06f, -1.3f + (window * 0.87f), 1.27f + floor, 1.1f);
                    }
                }
            }

            for (int i = 0; i <= 4; i++)
            {
                s.Box(CONCRETE, 0.1f, 6.1f, 0.1f, -1.75f + (i * 0.875f), 0f, 1.12f);
            }

            s.Box(CONCRETE, 3.9f, 0.35f, 3.3f, 0f, 6.2f, -0.4f);
            s.Box(METAL, 1.4f, 0.7f, 1.1f, -0.5f, 6.5f, -0.8f);
            s.Tube(METAL, 0.05f, 0.05f, 1.9f, 1.1f, 6.5f, -1f, 6);
            s.Ball(RED, 0.13f, 1.1f, 8.45f, -1f, 8);
            s.Box(DARK, 1.4f, 0.85f, 0.16f, 0f, 0f, 1.15f);
            s.Box(CONCRETE, 2f, 0.14f, 1f, 0f, 1.02f, 1.5f);
        }

        public static void DrawJeweller(MeshSketch s)
        {
            s.Box(STONE, 4.8f, 0.3f, 4f, 0f, 0f, -0.2f);
            s.Box(PLASTER, 4f, 2.9f, 3f, 0f, 0.3f, -0.4f);
            for (int i = 0; i < 4; i++)
            {
                float x = -1.65f + (i * 1.1f);
                s.Tube(WHITE, 0.17f, 0.2f, 2.5f, x, 0.4f, 1.45f, 10);
                s.Box(STONE, 0.5f, 0.15f, 0.5f, x, 0.3f, 1.45f);
            }

            s.Box(STONE, 4.5f, 0.4f, 3.9f, 0f, 3f, -0.1f);
            s.Tube(PLASTER, 1.25f, 1.3f, 0.7f, 0f, 3.4f, -0.4f, 20);
            s.Ball(GOLD, 1.28f, 0f, 4.1f, -0.4f, 22);
            s.Tube(GOLD, 0.03f, 0.1f, 0.7f, 0f, 5.3f, -0.4f, 8);
            s.Box(DOOR, 1f, 1.9f, 0.1f, 0f, 0.3f, 1.13f);
            s.Box(LAMP, 0.7f, 1.1f, 0.1f, -1.2f, 0.9f, 1.13f);
            s.Box(LAMP, 0.7f, 1.1f, 0.1f, 1.2f, 0.9f, 1.13f);
        }

        public static void DrawCarDealer(MeshSketch s)
        {
            s.Box(CONCRETE, 5f, 0.12f, 4.8f, 0f, 0f, 0f);
            s.Box(CREAM, 4.8f, 2.2f, 2.2f, 0f, 0.1f, -1.2f);
            s.Box(GLASS, 4.3f, 1.55f, 0.1f, 0f, 0.3f, -0.08f);
            for (int i = 0; i < 5; i++)
            {
                s.Box(DARK, 0.09f, 1.6f, 0.16f, -2.1f + (i * 1.05f), 0.3f, -0.07f);
            }

            s.Box(RED, 5f, 0.45f, 2.5f, 0f, 2.3f, -1.15f);
            s.Box(CREAM, 2.6f, 0.5f, 0.12f, 0f, 2.75f, 0.02f);
            s.Tube(CREAM, 1.35f, 1.45f, 0.22f, 0.3f, 0.12f, 1.3f, 26);
            Goods.DrawCar(s, RED, 0.3f, 0.34f, 1.3f, 0.5f);
        }

        private static void DrawAppleTree(MeshSketch s, float x, float z)
        {
            s.Tube(BARK, 0.13f, 0.18f, 1.6f, x, 0f, z, 8);
            s.Ball(LEAF, 1.1f, x, 2.4f, z, 12);
            s.Ball(LEAF_LIGHT, 0.8f, x + 0.55f, 2.9f, z + 0.3f, 12);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 2.4f;
                s.Ball(APPLE, 0.13f, x + (MathF.Cos(angle) * 1.1f), 2.1f + (i * 0.13f), z + (MathF.Abs(MathF.Sin(angle)) * 0.95f) + 0.15f, 8);
            }
        }
    }
}

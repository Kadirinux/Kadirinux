using System;
using static Yawa.Town.Core.TownPalette;

namespace Yawa.Town.Core
{
    /// <summary>Zemin, yollar, ağaçlar ve arka plandaki evler.</summary>
    internal static class Streets
    {
        private const int FIRST = -3;
        private const int LAST = 6;
        private const float GROUND = 90f;
        private const uint SEED = 41;

        private static readonly int[] HousePaints = { 0xE9D8B4, 0xE6C39A, 0xD9DCC6, 0xEFE5D0 };
        private static readonly int[] Flowers = { YELLOW, RED, CREAM };

        public static void Draw(MeshSketch s)
        {
            float middle = TownLayout.MIDDLE;
            var dice = new Dice(SEED);
            s.Box(GRASS, GROUND, 0.1f, GROUND, middle, -0.16f, middle);
            for (int pass = 0; pass < 2; pass++)
            {
                // Önce kaldırım, sonra üstüne daha dar asfalt.
                float width = pass == 0 ? 3.5f : 2.1f, y = pass == 0 ? -0.08f : -0.055f;
                for (int k = FIRST; k <= LAST; k++)
                {
                    float line = (k + 0.5f) * TownLayout.BLOCK;
                    s.Box(pass == 0 ? PAVEMENT : ASPHALT, GROUND, 0.06f, width, middle, y, line);
                    s.Box(pass == 0 ? PAVEMENT : ASPHALT, width, 0.061f, GROUND, line, y, middle);
                }
            }

            for (int i = FIRST; i <= LAST; i++)
            {
                for (int j = FIRST; j <= LAST; j++)
                {
                    DrawLot(s, dice, i, j);
                }
            }

            Goods.DrawCar(s, BLUE, 5f, 0f, 8.2f, MathF.PI / 2f);
            Goods.DrawCar(s, YELLOW, 14.5f, 0f, 25.5f, 0f);
            Goods.DrawCar(s, GREEN, 25.5f, 0f, 13f, MathF.PI / 2f);
        }

        private static void DrawLot(MeshSketch s, Dice dice, int i, int j)
        {
            float x = i * TownLayout.BLOCK, z = j * TownLayout.BLOCK;
            TownPlace? place = TownLayout.FindAt(x, z);
            if (place != null)
            {
                DrawGarden(s, dice, place, x, z);
            }
            else if ((i + j) % 2 == 0 && i != j)
            {
                DrawHouse(s, dice, x, z);
            }
            else
            {
                for (int k = 0; k < 6; k++)
                {
                    DrawTree(s, x + dice.Spread(6f), z + dice.Spread(6f), 0.7f + (dice.Next() * 0.6f));
                }

                for (int k = 0; k < 9; k++)
                {
                    s.Ball(Flowers[k % Flowers.Length], 0.1f, x + dice.Spread(6.4f), 0.1f, z + dice.Spread(6.4f), 6);
                }
            }
        }

        private static void DrawGarden(MeshSketch s, Dice dice, TownPlace place, float x, float z)
        {
            // Çapraz duran yapıların önü açık kalsın: ağaçlar yalnızca arkadaki köşeye dikilir.
            if (place.IsLandmark)
            {
                DrawTree(s, x - 2.9f, z - 2.9f, 0.9f);
                return;
            }

            DrawTree(s, x - 2.9f, z - 2.9f, 0.8f + (dice.Next() * 0.3f));
            DrawTree(s, x + 2.9f, z - 2.9f, 0.8f + (dice.Next() * 0.3f));
        }

        private static void DrawHouse(MeshSketch s, Dice dice, float x, float z)
        {
            const float DEPTH = 2.8f;
            float width = 2.4f + (dice.Next() * 1.2f), height = 1.8f + (dice.Next() * 2f);
            s.At(x, z, dice.Next() < 0.75f ? MathF.PI / 2f : 0f);
            s.Box(HousePaints[(int)(dice.Next() * HousePaints.Length)], width, height, DEPTH, 0f, 0f, 0f);
            s.Roof(TILE, TILE_DARK, width + 0.6f, 3.4f, 1.2f, 0f, height, 0f);
            for (int floor = 0; floor < (height > 2.8f ? 2 : 1); floor++)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    s.Box(CREAM, 0.52f, 0.74f, 0.06f, side * width / 4f, 0.73f + (floor * 1.4f), 1.42f);
                    s.Box(GLASS_DARK, 0.4f, 0.6f, 0.1f, side * width / 4f, 0.8f + (floor * 1.4f), 1.42f);
                }
            }

            s.At(0f, 0f);
            DrawTree(s, x + 2.6f, z + 2.3f, 0.9f);
            DrawTree(s, x - 2.7f, z - 2f, 1.05f);
        }

        private static void DrawTree(MeshSketch s, float x, float z, float size)
        {
            s.Tube(BARK, 0.09f * size, 0.13f * size, size, x, 0f, z, 6);
            s.Ball(LEAF, 0.72f * size, x, 1.5f * size, z, 8);
            s.Ball(LEAF_LIGHT, 0.5f * size, x + (0.3f * size), 1.95f * size, z + (0.15f * size), 8);
        }

        /// <summary>Mahalle her açılışta aynı görünsün diye tohumu sabit zar.</summary>
        private sealed class Dice
        {
            private uint state;

            public Dice(uint seed) => state = seed;

            public float Next()
            {
                state = (uint)((state * 16807UL) % 2147483647UL);
                return state / 2147483647f;
            }

            public float Spread(float width) => (Next() - 0.5f) * width;
        }
    }
}

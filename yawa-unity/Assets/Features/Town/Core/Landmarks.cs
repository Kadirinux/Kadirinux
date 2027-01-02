using System;
using System.Numerics;
using static Yawa.Town.Core.TownPalette;

namespace Yawa.Town.Core
{
    /// <summary>Sekmelerin mahalledeki yeri: oyuncunun dükkânı, deposu ve sezon kürsüsünün durduğu meydan.</summary>
    internal static class Landmarks
    {
        private static readonly float[] BasketColumns = { -1.45f, 0f, 1.45f };

        /// <summary>Tezgâhtaki üç ilanın oturduğu yerler; ölçü tek metrelik mal içindir.</summary>
        public static readonly Vector3[] StallSlots =
        {
            new Vector3(BasketColumns[0], 1.06f, 1.3f), new Vector3(BasketColumns[1], 1.06f, 1.3f), new Vector3(BasketColumns[2], 1.06f, 1.3f),
        };

        /// <summary>Depodaki paletler: arka sıra önce dolar.</summary>
        public static readonly Vector3[] DepotSlots =
        {
            new Vector3(-1.7f, 0.3f, -0.9f), new Vector3(0f, 0.3f, -0.9f), new Vector3(1.7f, 0.3f, -0.9f),
            new Vector3(-1.7f, 0.3f, 0.75f), new Vector3(0f, 0.3f, 0.75f), new Vector3(1.7f, 0.3f, 0.75f),
        };

        /// <summary>Kürsü basamakları: birinci, ikinci, üçüncü.</summary>
        public static readonly Vector3[] PodiumSlots =
        {
            new Vector3(0f, 1.2f, 1.2f), new Vector3(-1.35f, 0.85f, 1.2f), new Vector3(1.35f, 0.6f, 1.2f),
        };

        public static void DrawPlayerShop(MeshSketch s)
        {
            s.Box(WOOD_LIGHT, 5.6f, 0.14f, 4.8f, 0f, 0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                s.Box(WOOD, 5.6f, 0.02f, 0.05f, 0f, 0.14f, -2f + (i * 0.8f));
            }

            // Arka duvar ve raflar açıkta kalsın diye tente yalnızca duvarın üstünü örter.
            s.Box(CREAM, 4.8f, 2.7f, 0.3f, 0f, 0.14f, -1.9f);
            s.Box(GREEN, 4.9f, 0.5f, 0.34f, 0f, 0.14f, -1.9f);
            for (int shelf = 0; shelf < 2; shelf++)
            {
                float y = 1.15f + (shelf * 0.8f);
                s.Box(WOOD_DARK, 4.4f, 0.1f, 0.5f, 0f, y, -1.55f);
                for (int i = 0; i < 7; i++)
                {
                    int color = new[] { RED, YELLOW, GREEN, BLUE, CREAM }[((shelf * 3) + (i * 2)) % 5];
                    if (((shelf * 2) + i) % 3 == 0)
                    {
                        s.Box(color, 0.36f, 0.32f, 0.3f, -1.85f + (i * 0.61f), y + 0.1f, -1.55f);
                    }
                    else
                    {
                        s.Tube(color, 0.13f, 0.15f, 0.38f, -1.85f + (i * 0.61f), y + 0.1f, -1.55f, 10);
                        s.Tube(WOOD_LIGHT, 0.14f, 0.14f, 0.06f, -1.85f + (i * 0.61f), y + 0.48f, -1.55f, 10);
                    }
                }
            }

            s.Awning(GREEN, CREAM, 5.2f, 1.1f, 0f, 3f, -1.5f);
            s.Box(DOOR, 3f, 0.62f, 0.14f, 0f, 3.35f, -1.75f);
            s.Box(GOLD_LIGHT, 2.8f, 0.44f, 0.16f, 0f, 3.44f, -1.74f);
            s.Tube(GOLD, 0.3f, 0.3f, 0.12f, 0f, 3.6f, -1.62f, 18, 0f, MathF.PI / 2f);

            s.Box(WOOD_DARK, 4.7f, 0.92f, 1.05f, 0f, 0.14f, 1.3f);
            s.Box(WOOD, 4.85f, 0.1f, 1.2f, 0f, 0.98f, 1.3f);
            for (int i = 0; i < 6; i++)
            {
                s.Box(WOOD, 0.62f, 0.7f, 0.05f, -1.95f + (i * 0.78f), 0.24f, 1.84f);
            }

            DrawLamp(s, -2.55f, -1.6f);
            DrawLamp(s, 2.55f, -1.6f);
        }

        /// <summary>Bağla Sat'ın yeri: dükkânın yanındaki çay masası. Bilen oturur, bilmeyeni oyalamaz.</summary>
        public static void DrawTeaTable(MeshSketch s)
        {
            s.Tube(WOOD_DARK, 0.09f, 0.3f, 0.7f, 0f, 0f, 0f, 10);
            s.Tube(WOOD, 0.72f, 0.72f, 0.1f, 0f, 0.7f, 0f, 24);
            s.Box(DOOR, 0.72f, 0.06f, 0.56f, 0f, 0.8f, 0f, 0.4f);
            for (int i = 0; i < 6; i++)
            {
                s.Ball(new[] { RED, YELLOW, GREEN }[i % 3], 0.075f, -0.2f + (i % 3 * 0.2f), 0.91f, -0.1f + (i / 3 * 0.2f), 8);
            }

            s.Tube(WHITE, 0.13f, 0.13f, 0.03f, 0.5f, 0.8f, 0.28f, 12);
            s.Tube(BRICK, 0.06f, 0.05f, 0.16f, 0.5f, 0.83f, 0.28f, 10);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Tube(RED, 0.26f, 0.24f, 0.12f, side * 1.05f, 0.42f, 0.2f, 14);
                s.Tube(WOOD_DARK, 0.2f, 0.24f, 0.42f, side * 1.05f, 0f, 0.2f, 8);
            }
        }

        public static void DrawDepot(MeshSketch s)
        {
            s.Box(CONCRETE, 6f, 0.14f, 4.6f, 0f, 0f, -0.1f);
            s.Box(BRICK, 6f, 1.9f, 0.3f, 0f, 0.1f, -2.35f);
            s.Box(TILE, 6.2f, 0.16f, 0.5f, 0f, 2f, -2.35f);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Box(BRICK, 0.3f, 1.1f, 4.4f, side * 2.95f, 0.1f, -0.2f);
                s.Box(TILE, 0.46f, 0.14f, 4.5f, side * 2.95f, 1.2f, -0.2f);
            }

            s.Box(DOOR, 1.7f, 1.5f, 0.1f, 0f, 0.14f, -2.18f);
            s.Box(WOOD, 0.1f, 1.5f, 0.14f, 0f, 0.14f, -2.16f);
            foreach (Vector3 slot in DepotSlots)
            {
                for (int i = 0; i < 3; i++)
                {
                    s.Box(WOOD_LIGHT, 1.4f, 0.08f, 0.36f, slot.X, 0.22f, slot.Z - 0.46f + (i * 0.46f));
                }

                s.Box(WOOD_DARK, 0.12f, 0.1f, 1.25f, slot.X - 0.5f, 0.13f, slot.Z);
                s.Box(WOOD_DARK, 0.12f, 0.1f, 1.25f, slot.X + 0.5f, 0.13f, slot.Z);
            }

            // El arabası
            s.Box(BLUE, 0.7f, 0.07f, 0.5f, 2.2f, 0.3f, 1.95f, 0.3f);
            s.Tube(BLACK, 0.12f, 0.12f, 0.08f, 1.95f, 0.18f, 2.2f, 12, 0.3f, MathF.PI / 2f);
            s.Tube(BLACK, 0.12f, 0.12f, 0.08f, 2.5f, 0.18f, 2.05f, 12, 0.3f, MathF.PI / 2f);
        }

        public static void DrawSquare(MeshSketch s)
        {
            s.Tube(STONE, 3.6f, 3.7f, 0.1f, 0f, 0f, 0f, 36);
            s.Tube(PAVEMENT, 3.1f, 3.1f, 0.03f, 0f, 0.1f, 0f, 36);
            s.Tube(STONE, 1.6f, 1.7f, 0.5f, 0f, 0f, -1.4f, 24);
            s.Tube(WATER, 1.4f, 1.4f, 0.06f, 0f, 0.48f, -1.4f, 24);
            s.Tube(STONE, 0.18f, 0.3f, 1.7f, 0f, 0.4f, -1.4f, 12);
            s.Tube(STONE, 0.8f, 0.2f, 0.26f, 0f, 2f, -1.4f, 18);
            s.Tube(WATER, 0.68f, 0.68f, 0.05f, 0f, 2.24f, -1.4f, 18);
            s.Ball(GOLD, 0.2f, 0f, 2.45f, -1.4f, 12);

            int[] fronts = { GOLD, METAL, CRUST };
            for (int i = 0; i < PodiumSlots.Length; i++)
            {
                Vector3 slot = PodiumSlots[i];
                s.Box(CREAM, 1.3f, slot.Y, 1.2f, slot.X, 0f, slot.Z);
                s.Box(RED, 1.32f, 0.06f, 1.22f, slot.X, slot.Y - 0.06f, slot.Z);
                s.Tube(fronts[i], 0.24f, 0.24f, 0.06f, slot.X, (slot.Y / 2f) - 0.03f, slot.Z + 0.62f, 18, 0f, MathF.PI / 2f);
            }

            foreach (float side in new[] { -1f, 1f })
            {
                s.Tube(WOOD_DARK, 0.05f, 0.07f, 3.2f, side * 2.6f, 0f, 0.6f, 8);
                for (int i = 0; i < 4; i++)
                {
                    s.Box(i % 2 == 0 ? RED : CREAM, 0.7f - (i * 0.12f), 0.2f, 0.05f, (side * 2.6f) + 0.38f - (i * 0.06f), 2.95f - (i * 0.2f), 0.6f);
                }
            }
        }

        private static void DrawLamp(MeshSketch s, float x, float z)
        {
            s.Tube(DARK, 0.05f, 0.08f, 2.3f, x, 0.14f, z, 8);
            s.Ball(LAMP, 0.2f, x, 2.6f, z, 12);
            s.Tube(DARK, 0.03f, 0.24f, 0.14f, x, 2.74f, z, 10);
        }
    }
}

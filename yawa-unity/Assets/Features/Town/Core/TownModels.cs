using System;
using System.Collections.Generic;

namespace Yawa.Town.Core
{
    /// <summary>Çizilebilen bütün modellerin adları. Yeni model eklenince yalnızca bu liste değişir.</summary>
    public static class TownModels
    {
        public const string STREETS = "streets";
        public const string TEA_TABLE = "tea-table";
        public const string CHEST = "good:sandik";
        public const string CRATE = "crate";
        public const string PERSON_BODY = "person-body";
        public const string PERSON_HEAD = "person-head";
        public const string PERSON_HAIR = "person-hair";

        private const string GOOD_PREFIX = "good:";
        private const string PLACE_PREFIX = "place:";
        private const string BOARDS_PREFIX = "boards:";
        private const string CAST_PREFIX = "cast:";

        private static readonly Dictionary<string, Action<MeshSketch>> Drawings = new Dictionary<string, Action<MeshSketch>>
        {
            [STREETS] = Streets.Draw,
            [TEA_TABLE] = Landmarks.DrawTeaTable,
            [CRATE] = DrawCrate,
            [PERSON_BODY] = Cast.DrawPersonBody,
            [PERSON_HEAD] = Cast.DrawPersonHead,
            [PERSON_HAIR] = Cast.DrawPersonHair,
            [PLACE_PREFIX + "elma"] = Buildings.DrawGreengrocer,
            [PLACE_PREFIX + "ekmek"] = Buildings.DrawBakery,
            [PLACE_PREFIX + "telefon"] = Buildings.DrawPhoneShop,
            [PLACE_PREFIX + "bilgisayar"] = Buildings.DrawSchool,
            [PLACE_PREFIX + "altin"] = Buildings.DrawJeweller,
            [PLACE_PREFIX + "araba"] = Buildings.DrawCarDealer,
            [PLACE_PREFIX + TownLayout.SQUARE] = Landmarks.DrawSquare,
            [PLACE_PREFIX + TownLayout.SHOP] = Landmarks.DrawPlayerShop,
            [PLACE_PREFIX + TownLayout.DEPOT] = Landmarks.DrawDepot,
            [BOARDS_PREFIX + "elma"] = s => Buildings.DrawBoards(s, (-1.05f, 1.5f, 1.35f, 2.3f), (1.15f, 1.5f, 1.35f, 2.3f)),
            [BOARDS_PREFIX + "ekmek"] = s => Buildings.DrawBoards(s, (0.75f, 1.35f, 1.4f, 2f), (-1.2f, 0.95f, 1.35f, 1.25f)),
            [BOARDS_PREFIX + "telefon"] = s => Buildings.DrawBoards(s, (-1.1f, 1.2f, 1.36f, 1.5f), (1.1f, 1.2f, 1.36f, 1.5f)),
            [BOARDS_PREFIX + "bilgisayar"] = s => Buildings.DrawBoards(s, (0f, 0.85f, 0.8f, 1.2f), (-1.52f, 2.35f, 0.55f, 1.6f), (1.52f, 0.95f, 0.55f, 1.6f)),
            [BOARDS_PREFIX + "altin"] = s => Buildings.DrawBoards(s, (0f, 1.35f, 1.75f, 1.3f), (-1.15f, 1.45f, 1.75f, 1f), (1.15f, 1.45f, 1.75f, 1f)),
            [BOARDS_PREFIX + "araba"] = s => Buildings.DrawBoards(s, (-1.1f, 1.1f, 0.1f, 1.9f), (1.1f, 1.1f, 0.1f, 1.9f)),
            [GOOD_PREFIX + "elma"] = Goods.DrawApple,
            [GOOD_PREFIX + "ekmek"] = Goods.DrawBread,
            [GOOD_PREFIX + "telefon"] = Goods.DrawPhone,
            [GOOD_PREFIX + "bilgisayar"] = Goods.DrawComputer,
            [GOOD_PREFIX + "altin"] = Goods.DrawGold,
            [GOOD_PREFIX + "araba"] = Goods.DrawCarGood,
            [GOOD_PREFIX + "elmas_kilic"] = Goods.DrawDiamondSword,
            [GOOD_PREFIX + "altin_tac"] = Goods.DrawCrown,
            [GOOD_PREFIX + "ejderha_yumurtasi"] = Goods.DrawDragonEgg,
            [CHEST] = Goods.DrawChest,
            [CAST_PREFIX + "tombik"] = Cast.DrawTombik,
            [CAST_PREFIX + "telas"] = Cast.DrawTelas,
            [CAST_PREFIX + "hesna"] = Cast.DrawHesna,
            [CAST_PREFIX + "fiyaka"] = Cast.DrawFiyaka,
        };

        public static IReadOnlyCollection<string> Names => Drawings.Keys;

        public static string ForPlace(string placeId) => PLACE_PREFIX + placeId;

        /// <summary>Kendi modeli olmayan ürün oyuncu markasıdır, mühürlü paketle gösterilir.</summary>
        public static string ForGood(string productId) => GOOD_PREFIX + productId;

        public static string ForCast(string companionId) => CAST_PREFIX + companionId;

        public static MeshSketch Draw(string name)
        {
            var sketch = new MeshSketch();
            if (Drawings.TryGetValue(name, out Action<MeshSketch>? drawing))
            {
                drawing(sketch);
            }
            else if (name.StartsWith(GOOD_PREFIX, StringComparison.Ordinal))
            {
                Goods.DrawBrandBox(sketch);
            }
            else
            {
                throw new ArgumentException($"Bilinmeyen model: {name}", nameof(name));
            }

            return sketch;
        }

        private static void DrawCrate(MeshSketch s)
        {
            s.Box(TownPalette.WOOD, 0.72f, 0.5f, 0.72f, 0f, 0f, 0f);
            s.Box(TownPalette.WOOD_DARK, 0.76f, 0.08f, 0.76f, 0f, 0.06f, 0f);
            s.Box(TownPalette.WOOD_DARK, 0.76f, 0.08f, 0.76f, 0f, 0.36f, 0f);
        }
    }
}

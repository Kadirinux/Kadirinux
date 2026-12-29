using Yawa.Companions.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>Çarşının boya kutusu: nar kırmızısı, zerdeçal, çini yeşili ve lacivert. Renkler yalnızca buradan alınır.</summary>
    internal static class Paint
    {
        public static readonly Ink Line = Ink.Hex(0x3A2430);
        public static readonly Ink White = Ink.Hex(0xFFFCF5);
        public static readonly Ink Paper = Ink.Hex(0xFFF3D9);
        public static readonly Ink PaperDark = Ink.Hex(0xE6C991);
        public static readonly Ink Soft = Ink.Hex(0x7B5A5E);

        public static readonly Ink Pomegranate = Ink.Hex(0xD62F3F);
        public static readonly Ink PomegranateDark = Ink.Hex(0x931A35);
        public static readonly Ink PomegranateLight = Ink.Hex(0xF4615C);
        public static readonly Ink Turmeric = Ink.Hex(0xFFC21A);
        public static readonly Ink TurmericDark = Ink.Hex(0xDB8400);
        public static readonly Ink TurmericLight = Ink.Hex(0xFFE57A);
        public static readonly Ink Leaf = Ink.Hex(0x4FB82B);
        public static readonly Ink LeafDark = Ink.Hex(0x2B7A24);
        public static readonly Ink LeafLight = Ink.Hex(0x93DE4F);
        public static readonly Ink Tile = Ink.Hex(0x15654A);
        public static readonly Ink TileDark = Ink.Hex(0x0C4437);
        public static readonly Ink TileLight = Ink.Hex(0x2A8A62);
        public static readonly Ink Navy = Ink.Hex(0x2B4FA8);
        public static readonly Ink NavyDark = Ink.Hex(0x1B3279);
        public static readonly Ink NavyLight = Ink.Hex(0x5C83E0);

        public static readonly Ink Wood = Ink.Hex(0xC9763A);
        public static readonly Ink WoodDark = Ink.Hex(0x8E4526);
        public static readonly Ink WoodLight = Ink.Hex(0xE9A25B);

        public static Ink Tone(CompanionId companion) => CharacterDefinition.Get(companion).Accent;

        /// <summary>Nadirlik her yerde aynı renkle okunur: tahta, lacivert, mor, altın.</summary>
        public static Ink Face(Rarity rarity) => rarity switch
        {
            Rarity.Common => Ink.Hex(0xE2A067),
            Rarity.Rare => Ink.Hex(0x4C78DC),
            Rarity.Epic => Ink.Hex(0xA94FC4),
            _ => Ink.Hex(0xFFB81F),
        };

        public static Ink Lip(Rarity rarity) => rarity switch
        {
            Rarity.Common => Ink.Hex(0xA9643A),
            Rarity.Rare => Ink.Hex(0x2A4A9E),
            Rarity.Epic => Ink.Hex(0x6F2B8C),
            _ => Ink.Hex(0xCF7400),
        };

        public static Ink Glint(Rarity rarity) => rarity switch
        {
            Rarity.Common => Ink.Hex(0xF3C48F),
            Rarity.Rare => Ink.Hex(0x7FA3F5),
            Rarity.Epic => Ink.Hex(0xD487E8),
            _ => Ink.Hex(0xFFE27A),
        };

        public static string Name(Rarity rarity) => rarity switch
        {
            Rarity.Common => "Sıradan",
            Rarity.Rare => "Nadir",
            Rarity.Epic => "Destansı",
            _ => "Efsane",
        };
    }
}

using System;
using System.Collections.Generic;

namespace Yawa.Bazaar.Core
{
    public enum Rarity { Common, Rare, Epic, Legendary }

    public enum GoodId { Bread, Apple, Phone, Computer, Gold, Car }

    /// <summary>Satılmaz, albümde kalır. İlk üçü taslaktaki sezon koleksiyonudur.</summary>
    public enum TreasureId { DiamondSword, GoldenCrown, DragonEgg, MagicLamp, Saz, CopperEwer, Pearl, OldMap, Compass }

    public enum StreetId { Neighbourhood, Harbour, Antiques }

    /// <summary>Uğurlar bir pazarlık kuralını değiştirir. Her biri ayrı bir oynayış biçimini güçlendirir.</summary>
    public enum CharmId { EvilEye, Teapot, Scales, WideAwning, GoldTooth, Pomegranate, Drum, Newspaper, Whistle }

    public sealed class Good
    {
        public Good(GoodId id, string name, int baseValue, Rarity rarity, int firstDay)
        {
            Id = id;
            Name = name;
            BaseValue = baseValue;
            Rarity = rarity;
            FirstDay = firstDay;
        }

        public GoodId Id { get; }
        public string Name { get; }
        public int BaseValue { get; }
        public Rarity Rarity { get; }

        /// <summary>Toptancıya geldiği ilk gün. Her iki günde yeni bir mal açılır ki sezonun ortası da merak uyandırsın.</summary>
        public int FirstDay { get; }
    }

    public sealed class Treasure
    {
        public Treasure(TreasureId id, string name, Rarity rarity, int value)
        {
            Id = id;
            Name = name;
            Rarity = rarity;
            Value = value;
        }

        public TreasureId Id { get; }
        public string Name { get; }
        public Rarity Rarity { get; }
        public int Value { get; }
    }

    public sealed class Charm
    {
        public Charm(CharmId id, string name, string effect, Rarity rarity)
        {
            Id = id;
            Name = name;
            Effect = effect;
            Rarity = rarity;
        }

        public CharmId Id { get; }
        public string Name { get; }
        public string Effect { get; }
        public Rarity Rarity { get; }
    }

    public sealed class Street
    {
        public Street(StreetId id, string name, string promise, string risk, int firstDay, int customers, float generosity, int extraTea,
            float thiefChance, int sellers)
        {
            Id = id;
            Name = name;
            Promise = promise;
            Risk = risk;
            FirstDay = firstDay;
            Customers = customers;
            Generosity = generosity;
            ExtraTea = extraTea;
            ThiefChance = thiefChance;
            Sellers = sellers;
        }

        public StreetId Id { get; }
        public string Name { get; }
        public string Promise { get; }
        public string Risk { get; }
        public int FirstDay { get; }
        public int Customers { get; }

        /// <summary>Müşterilerin ödeyebileceği en yüksek fiyatın çarpanı.</summary>
        public float Generosity { get; }
        public int ExtraTea { get; }

        /// <summary>Her müşteriden sonra yankesici gelme olasılığı.</summary>
        public float ThiefChance { get; }
        public int Sellers { get; }
    }

    public static class Catalog
    {
        private static readonly Good[] Goods =
        {
            new Good(GoodId.Bread, "Ekmek", 5, Rarity.Common, 1),
            new Good(GoodId.Apple, "Elma", 9, Rarity.Common, 1),
            new Good(GoodId.Phone, "Telefon", 26, Rarity.Rare, 1),
            new Good(GoodId.Computer, "Bilgisayar", 60, Rarity.Rare, 3),
            new Good(GoodId.Gold, "Altın külçe", 140, Rarity.Epic, 4),
            new Good(GoodId.Car, "Araba", 340, Rarity.Legendary, 5),
        };

        private static readonly Treasure[] Treasures =
        {
            new Treasure(TreasureId.DiamondSword, "Elmas kılıç", Rarity.Legendary, 260),
            new Treasure(TreasureId.GoldenCrown, "Altın taç", Rarity.Legendary, 300),
            new Treasure(TreasureId.DragonEgg, "Ejderha yumurtası", Rarity.Legendary, 340),
            new Treasure(TreasureId.MagicLamp, "Sihirli lamba", Rarity.Epic, 130),
            new Treasure(TreasureId.Saz, "Dedenin sazı", Rarity.Epic, 110),
            new Treasure(TreasureId.CopperEwer, "Bakır ibrik", Rarity.Rare, 45),
            new Treasure(TreasureId.Pearl, "Boğaz incisi", Rarity.Epic, 120),
            new Treasure(TreasureId.OldMap, "Eski harita", Rarity.Rare, 40),
            new Treasure(TreasureId.Compass, "Kaptan pusulası", Rarity.Rare, 50),
        };

        private static readonly Charm[] Charms =
        {
            new Charm(CharmId.EvilEye, "Nazar boncuğu", "Her gün ilk kırdığın müşteri çayını dökmez.", Rarity.Rare),
            new Charm(CharmId.Teapot, "Çift demlik", "Her müşteri bir bardak fazla çay içer.", Rarity.Rare),
            new Charm(CharmId.Scales, "Kefeli terazi", "Fiyat sınırın dörtte üçüne gelince çan çalar.", Rarity.Epic),
            new Charm(CharmId.WideAwning, "Geniş tente", "Tezgâhına iki göz daha eklenir.", Rarity.Common),
            new Charm(CharmId.GoldTooth, "Altın diş", "Tam isabet saymak kolaylaşır.", Rarity.Epic),
            new Charm(CharmId.Pomegranate, "Bereket narı", "İstediği malı bulan müşteri çok daha cömert olur.", Rarity.Rare),
            new Charm(CharmId.Drum, "Çarşı davulu", "Seri ikramiyesi ikiye katlanır.", Rarity.Epic),
            new Charm(CharmId.Newspaper, "Sabah gazetesi", "Yarının dedikodusu hep doğru çıkar.", Rarity.Common),
            new Charm(CharmId.Whistle, "Bekçi düdüğü", "Yankesici tek dokunuşta kaçar, bahşişi artar.", Rarity.Common),
        };

        private static readonly Street[] Streets =
        {
            new Street(StreetId.Neighbourhood, "Mahalle", "Herkes sabırlı", "Kazanç az", 1, 6, 1f, 1, 0f, 0),
            new Street(StreetId.Harbour, "Liman", "Zengin müşteri", "Yankesici var", 2, 6, 1.32f, -1, 0.3f, 0),
            new Street(StreetId.Antiques, "Antikacılar", "Hazine çıkar", "Az müşteri", 2, 4, 1.12f, 0, 0f, 2),
        };

        public static IReadOnlyList<Good> AllGoods => Goods;
        public static IReadOnlyList<Treasure> AllTreasures => Treasures;
        public static IReadOnlyList<Charm> AllCharms => Charms;
        public static IReadOnlyList<Street> AllStreets => Streets;

        public static Good Get(GoodId id) => Goods[(int)id];
        public static Treasure Get(TreasureId id) => Treasures[(int)id];
        public static Charm Get(CharmId id) => Charms[(int)id];
        public static Street Get(StreetId id) => Streets[(int)id];

        /// <summary>Sıradan mal ucuz ve bol, efsane mal pahalı ve tek gelir.</summary>
        public static int GetSupply(Rarity rarity) => rarity switch
        {
            Rarity.Common => 6,
            Rarity.Rare => 4,
            Rarity.Epic => 3,
            Rarity.Legendary => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(rarity)),
        };
    }
}

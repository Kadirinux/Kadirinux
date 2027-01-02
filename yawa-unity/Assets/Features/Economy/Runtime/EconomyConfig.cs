#nullable enable
using System;
using System.Collections.Generic;

namespace Yawa.Economy
{
    /// <summary>Sistemin tanıdığı bir ürünün değişmeyen tanımı.</summary>
    public sealed class ProductDefinition
    {
        public ProductDefinition(
            string id,
            string name,
            decimal basePrice,
            decimal dailyCustomersPerTrader,
            int dailyWholesaleQuota,
            int space = 0,
            bool isCollectible = false)
        {
            Id = id;
            Name = name;
            BasePrice = basePrice;
            DailyCustomersPerTrader = dailyCustomersPerTrader;
            DailyWholesaleQuota = dailyWholesaleQuota;
            Space = space;
            IsCollectible = isCollectible;
        }

        public string Id { get; }
        public string Name { get; }
        public decimal BasePrice { get; }
        public decimal DailyCustomersPerTrader { get; }
        public int DailyWholesaleQuota { get; }

        /// <summary>Bir adedinin depoda kapladığı yer. Koleksiyon vitrinde durur, yer kaplamaz.</summary>
        public int Space { get; }

        public bool IsCollectible { get; }
    }

    /// <summary>
    /// Bir kasabalının hayali. İlk hayaller bir ticaret işiyle gerçekleşir ve kasabaya çalışan bir yer katar;
    /// devam dilekleri küçük birer hediyedir, mal ister.
    /// </summary>
    public sealed class DreamDefinition
    {
        public DreamDefinition(string id, string personName, string placeName, PlaceWork work, params Deed[] deeds)
        {
            Id = id;
            PersonName = personName;
            PlaceName = placeName;
            Work = work;
            Deeds = deeds;
        }

        /// <summary>
        /// Açılmış bir yerin devam dileği. Önceki dileklerin hepsi bittikten sonraki gün açılır, hayallerin
        /// sırasını beklemez; ödülü öyküsü ve sevgi puanıdır.
        /// </summary>
        public static DreamDefinition CreateChapter(string id, string placeDreamId, string personName, string placeName, string[] afterIds, params (string ProductId, int Quantity)[] needs) =>
            new DreamDefinition(id, personName, placeName, PlaceWork.None) { PlaceDreamId = placeDreamId, AfterIds = afterIds, Needs = needs };

        /// <summary>Devam dileğinde, açılmış yerin hayali; ilk hayalde null.</summary>
        public string? PlaceDreamId { get; private set; }

        public IReadOnlyList<string> AfterIds { get; private set; } = Array.Empty<string>();

        public string Id { get; }
        public string PersonName { get; }
        public string PlaceName { get; }

        /// <summary>Açılan yerin yaptığı iş; devam dileğinde yoktur.</summary>
        public PlaceWork Work { get; }

        /// <summary>Yeri açan ticaret işleri; devam dileğinde boş.</summary>
        public IReadOnlyList<Deed> Deeds { get; }

        /// <summary>Devam dileğinin istediği mallar; ilk hayalde boş.</summary>
        public IReadOnlyList<(string ProductId, int Quantity)> Needs { get; private set; } = Array.Empty<(string, int)>();
    }

    /// <summary>
    /// Bütün denge sayıları. Değerler simülasyonla seçildi; değiştirince SeasonBalanceTests çalıştırılmalı.
    /// </summary>
    public sealed class EconomyConfig
    {
        // Zaman
        public int HoursPerDay { get; set; } = 24;
        public int SeasonDays { get; set; } = 30;
        public int TaxIntervalDays { get; set; } = 7;
        public int CollectibleWindowDays { get; set; } = 3;

        // Başlangıç ve yeni sezon paketi
        public decimal StartingBalance { get; set; } = 1000m;
        public int StarterApples { get; set; } = 5;
        public int StarterBreads { get; set; } = 5;
        public int OpeningBargainQuantity { get; set; } = 4;

        // Toptancı ve ilan
        // Toptancı her sabah her mala piyasanın bu iki oranı arasında yeni fiyat biçer. Üst uç 1'i aşar:
        // o gün o malı almak kötü fikirdir.
        public decimal MinWholesaleRatio { get; set; } = 0.78m;
        public decimal MaxWholesaleRatio { get; set; } = 1.10m;

        // Sezonun ilk günü herkese aynı uygun fiyat: yeni oyuncunun ilk alışverişi zarar yazmasın.
        public decimal FirstDayWholesaleRatio { get; set; } = 0.88m;
        public decimal ScarcityQuotaRatio { get; set; } = 0.5m;
        public decimal ListingFeeRate { get; set; } = 0.02m;
        public decimal MinListingFee { get; set; } = 1m;
        public decimal MinListingPriceRatio { get; set; } = 0.25m;
        public decimal MaxListingPriceRatio { get; set; } = 3m;
        public int MaxListingsPerTrader { get; set; } = 12;
        public int MaxQuantityPerCommand { get; set; } = 999;

        // Depo: tezgâhtaki mal da yer kaplar, yoksa fazlası pahalı fiyata ilana konup saklanırdı
        public int StorageCapacity { get; set; } = 50;
        public int StoragePerDream { get; set; } = 10;
        public int BrandProductSpace { get; set; } = 1;

        // Müşteriler: oran, ilan fiyatı / piyasa fiyatıdır
        public decimal AlwaysBuyPriceRatio { get; set; } = 0.95m;
        public decimal NeverBuyPriceRatio { get; set; } = 1.25m;

        // Fiyat hareketi
        public decimal MinPriceRatio { get; set; } = 0.5m;
        public decimal MaxPriceRatio { get; set; } = 5m;
        public decimal MaxHourlyPriceChange { get; set; } = 0.15m;
        public decimal PressureStrength { get; set; } = 0.02m;
        public decimal FairValuePull { get; set; } = 0.06m;
        public decimal PriceNoise { get; set; } = 0.005m;
        public int PriceHistoryHours { get; set; } = 168;

        // Haberler: önce söylenti çıkar, süresi dolunca ya gerçekleşir ya boşa çıkar
        public int RumorLeadHours { get; set; } = 24;
        public decimal ExpertRumorShare { get; set; } = 0.7m;
        public decimal ExpertReliability { get; set; } = 0.85m;
        public decimal GossipReliability { get; set; } = 0.5m;
        public int NewsIntervalHours { get; set; } = 12;
        public int NewsDurationHours { get; set; } = 48;
        public decimal MinNewsImpact { get; set; } = 0.20m;
        public decimal MaxNewsImpact { get; set; } = 0.50m;
        public decimal MinNewsFactor { get; set; } = 0.6m;
        public decimal MaxNewsFactor { get; set; } = 2m;

        // Günlük siparişler ve destek
        public int DailyOrderCount { get; set; } = 3;
        public decimal OrderPriceRatio { get; set; } = 1.2m;
        public decimal OrderSizeOfNetWorth { get; set; } = 0.15m;
        public decimal MinOrderValue { get; set; } = 150m;
        public decimal MaxOrderValue { get; set; } = 10000m;
        public decimal AidNetWorthThreshold { get; set; } = 250m;

        // Teklif ve yorum
        public decimal MinOfferRatio { get; set; } = 0.5m;
        public int OfferLifetimeHours { get; set; } = 24;
        public int MaxOpenOffersPerTrader { get; set; } = 5;
        public int MaxCommentLength { get; set; } = 140;
        public int MaxCommentsPerListing { get; set; } = 3;

        // Yan oyun: günlük kazanç varlığın küçük bir payıdır, üç oyunda dolar
        public decimal SideGameDailyShare { get; set; } = 0.04m;
        public decimal MinSideGameDaily { get; set; } = 50m;
        public decimal MaxSideGameDaily { get; set; } = 1500m;
        public int SideGamePlaysPerDay { get; set; } = 3;

        // Kasabanın hayalleri: iki tanesi aynı anda açık olur ki oyuncu hangisine vereceğini seçsin
        public int OpenDreamCount { get; set; } = 2;

        // Açılan yerlerin işleri. Her biri günde bir kez çalışır, meydan açılınca iki kez.
        public int BakedBreads { get; set; } = 8;
        public int SwapBreads { get; set; } = 6;
        public int SwapApples { get; set; } = 3;
        public decimal CallPriceRatio { get; set; } = 0.88m;
        public decimal FlyerCustomerShare { get; set; } = 0.3m;
        public decimal DeclaredDayImpact { get; set; } = 0.20m;
        public decimal VillagePriceRatio { get; set; } = 1.10m;
        public int TruckSpace { get; set; } = 10;
        public int TruckHours { get; set; } = 6;

        // Kasabanın en sevilen esnafı: puan = (varlık + bağış x 3 + teslim edilen sipariş) / 10.
        // Bağış üç kat sayılır, çünkü verilen mal hem elden çıkar hem de artık para kazandırmaz.
        public decimal YawaPerPoint { get; set; } = 10m;
        public decimal DonationPointWeight { get; set; } = 3m;
        public decimal OrderPointWeight { get; set; } = 1m;

        // Oyun kapalıyken: en uzun yoklukta bile tezgâha en çok bir oyun günlük müşteri uğrar.
        // Süreler gerçek zamandır. Daha kısası "sen yokken" sayılmaz.
        public decimal AwayCustomerDays { get; set; } = 1m;
        public TimeSpan MinAwayTime { get; set; } = TimeSpan.FromMinutes(10);
        public TimeSpan MaxAwayTime { get; set; } = TimeSpan.FromHours(8);

        // Marka
        public decimal BrandRequiredBalance { get; set; } = 40000m;
        public decimal BrandFee { get; set; } = 20000m;
        public decimal RoyaltyRate { get; set; } = 0.05m;
        public decimal MinBrandPrice { get; set; } = 200m;
        public decimal MaxBrandPrice { get; set; } = 5000m;
        public decimal BrandProductionCostRatio { get; set; } = 0.6m;
        public decimal BrandDailyCustomerBudget { get; set; } = 6000m;
        public int MaxBrandsPerTrader { get; set; } = 3;
        public int MinNameLength { get; set; } = 2;
        public int MaxNameLength { get; set; } = 20;

        // Vergi
        public decimal TaxRate { get; set; } = 0.01m;
        public decimal TaxExemption { get; set; } = 10000m;
        public int TaxedTraderCount { get; set; } = 10;

        public IReadOnlyList<ProductDefinition> Products { get; set; } = CreateDefaultProducts();

        /// <summary>Açılma sırasıyla.</summary>
        public IReadOnlyList<DreamDefinition> Dreams { get; set; } = CreateDefaultDreams();

        /// <summary>Açılan yerlerin devam dilekleri. Yeni mal getirmez, eski mallara yeni amaç verir.</summary>
        public IReadOnlyList<DreamDefinition> Chapters { get; set; } = CreateDefaultChapters();

        public int SeasonHours => SeasonDays * HoursPerDay;

        public void Validate()
        {
            Require(HoursPerDay > 0 && SeasonDays > 0 && TaxIntervalDays > 0, "Zaman değerleri sıfırdan büyük olmalı.");
            Require(CollectibleWindowDays >= 0 && CollectibleWindowDays <= SeasonDays, "Koleksiyon dönemi sezona sığmalı.");
            Require(MinWholesaleRatio > 0m && MinWholesaleRatio < 1m, "Toptancının en iyi günü piyasanın altında olmalı.");
            Require(MinWholesaleRatio <= MaxWholesaleRatio, "Toptancı oranları ters.");
            Require(StorageCapacity > 0 && StoragePerDream >= 0, "Depo sınırı geçersiz.");
            Require(RumorLeadHours > 0, "Söylenti olaydan önce çıkmalı.");
            Require(YawaPerPoint > 0m, "Puan bölmesi sıfırdan büyük olmalı.");
            Require(AlwaysBuyPriceRatio < NeverBuyPriceRatio, "Müşteri fiyat aralığı ters.");
            Require(MinPriceRatio > 0m && MinPriceRatio < MaxPriceRatio, "Fiyat aralığı ters.");
            Require(BrandFee <= BrandRequiredBalance, "Marka ücreti gereken bakiyeyi aşamaz.");
            Require(MinBrandPrice > 0m && MinBrandPrice <= MaxBrandPrice, "Marka fiyat aralığı ters.");
            Require(MinOfferRatio > 0m && MinOfferRatio < 1m && OfferLifetimeHours > 0, "Teklif sınırları geçersiz.");
            Require(SideGamePlaysPerDay > 0 && MinSideGameDaily <= MaxSideGameDaily, "Yan oyun sınırları geçersiz.");
            Require(OpenDreamCount > 0, "Hayal sınırları geçersiz.");
            Require(BakedBreads > 0 && SwapBreads > 0 && SwapApples > 0 && TruckSpace > 0 && TruckHours > 0, "Yerlerin işleri sıfırdan büyük olmalı.");
            Require(CallPriceRatio > 0m && CallPriceRatio < 1m && VillagePriceRatio > 1m, "Yerlerin fiyatları oyuncuya yaramalı.");
            Require(FlyerCustomerShare >= 0m && FlyerCustomerShare <= 1m, "El ilanı payı 0 ile 1 arasında olmalı.");
            Require(AwayCustomerDays >= 0m && MinAwayTime > TimeSpan.Zero && MinAwayTime < MaxAwayTime, "Yokluk süreleri ters.");
            Require(NewsIntervalHours > 0 && NewsDurationHours > 0, "Haber süreleri sıfırdan büyük olmalı.");
        }

        private static void Require(bool isValid, string message)
        {
            if (!isValid)
            {
                throw new ArgumentException(message);
            }
        }

        // Her iş oyunun bir yanını öğretir ve sonra çalışacak yerin işine benzer: satış, kâr, pahalı mal, sipariş,
        // pazarlık, büyük ticaret. İlki başlangıçtaki ekmekle biter.
        private static IReadOnlyList<DreamDefinition> CreateDefaultDreams() => new[]
        {
            new DreamDefinition("firin", "Nermin Teyze", "Fırın", PlaceWork.Bake, new Deed(DeedKind.SellGoods, 3, ProductIds.BREAD)),
            new DreamDefinition("manav", "Halil Usta", "Manav", PlaceWork.Swap, new Deed(DeedKind.EarnProfit, 100, ProductIds.APPLE)),
            new DreamDefinition("santral", "Eczacı Ece", "Santral", PlaceWork.CallWholesaler, new Deed(DeedKind.SellGoods, 2, ProductIds.PHONE)),
            new DreamDefinition("okul", "Öğretmen Selin", "Okul", PlaceWork.HandOutFlyers, new Deed(DeedKind.DeliverOrders, 5)),
            new DreamDefinition("belediye", "Muhtar Rıza", "Belediye", PlaceWork.DeclareDay, new Deed(DeedKind.StrikeDeals, 3)),
            new DreamDefinition("garaj", "Kaptan Cemal", "Garaj", PlaceWork.SendTruck, new Deed(DeedKind.SellGoods, 1, ProductIds.CAR), new Deed(DeedKind.EarnProfit, 4000)),
            new DreamDefinition("meydan", "Tombik", "Meydan", PlaceWork.WorkTwice, new Deed(DeedKind.EarnProfit, 30000), new Deed(DeedKind.DeliverOrders, 10), new Deed(DeedKind.StrikeDeals, 5)),
        };

        // Her dilek, kasabada açılan başka bir yere bağlanır: oğul telefonla aranır, garaj açılınca döner.
        private static IReadOnlyList<DreamDefinition> CreateDefaultChapters() => new[]
        {
            DreamDefinition.CreateChapter("firin_kurabiye", "firin", "Nermin Teyze", "Fırın", new[] { "firin" }, (ProductIds.APPLE, 8), (ProductIds.BREAD, 6)),
            DreamDefinition.CreateChapter("firin_telefon", "firin", "Nermin Teyze", "Fırın", new[] { "firin_kurabiye", "santral" }, (ProductIds.PHONE, 1)),
            DreamDefinition.CreateChapter("firin_yusuf", "firin", "Fırıncı Yusuf", "Fırın", new[] { "firin_telefon", "garaj" }, (ProductIds.CAR, 1), (ProductIds.BREAD, 20)),
            DreamDefinition.CreateChapter("manav_sepet", "manav", "Halil Usta", "Manav", new[] { "manav" }, (ProductIds.APPLE, 14)),
            DreamDefinition.CreateChapter("manav_okul", "manav", "Halil Usta", "Manav", new[] { "manav_sepet", "okul" }, (ProductIds.APPLE, 24), (ProductIds.BREAD, 12)),
            DreamDefinition.CreateChapter("manav_terazi", "manav", "Halil Usta", "Manav", new[] { "manav_okul", "belediye" }, (ProductIds.GOLD, 1)),
        };

        private static IReadOnlyList<ProductDefinition> CreateDefaultProducts() => new[]
        {
            new ProductDefinition(ProductIds.BREAD, "Ekmek", 20m, 30m, 40, 1),
            new ProductDefinition(ProductIds.APPLE, "Elma", 100m, 12m, 16, 1),
            new ProductDefinition(ProductIds.PHONE, "Telefon", 1000m, 5m, 7, 2),
            new ProductDefinition(ProductIds.COMPUTER, "Bilgisayar", 2000m, 3m, 4, 4),
            new ProductDefinition(ProductIds.GOLD, "Altın Külçe", 5000m, 1.5m, 2, 3),
            new ProductDefinition(ProductIds.CAR, "Araba", 10000m, 1m, 2, 10),
            new ProductDefinition(ProductIds.DIAMOND_SWORD, "Elmas Kılıç", 100000m, 0m, 0, isCollectible: true),
            new ProductDefinition(ProductIds.GOLDEN_CROWN, "Altın Taç", 150000m, 0m, 0, isCollectible: true),
            new ProductDefinition(ProductIds.DRAGON_EGG, "Ejderha Yumurtası", 250000m, 0m, 0, isCollectible: true),
        };
    }

    /// <summary>Taslaktaki ürün kimlikleri; sunucu verisiyle uyum için korunur.</summary>
    public static class ProductIds
    {
        public const string BREAD = "ekmek";
        public const string APPLE = "elma";
        public const string PHONE = "telefon";
        public const string COMPUTER = "bilgisayar";
        public const string GOLD = "altin";
        public const string CAR = "araba";
        public const string DIAMOND_SWORD = "elmas_kilic";
        public const string GOLDEN_CROWN = "altin_tac";
        public const string DRAGON_EGG = "ejderha_yumurtasi";
    }
}

#nullable enable
using System.Collections.Generic;

namespace Yawa.Economy
{
    // Bu dosyadaki sınıflar yalnızca veri taşır; kayıt dosyasına veya veritabanına yazılabilsin
    // diye alanları açıktır. Oyun kodu bunları okur, değişiklik yalnızca EconomyEngine üzerinden yapılır.

    public enum ProductCategory
    {
        Basic,
        Brand,
        Collectible,
    }

    public enum NewsKind
    {
        /// <summary>Kıtlık: fiyat artar, toptancı kotası azalır.</summary>
        Scarcity,

        /// <summary>Bolluk: fiyat düşer.</summary>
        Glut,

        /// <summary>İlgi artışı: fiyat ve müşteri artar.</summary>
        DemandBoom,

        /// <summary>İlgi kaybı: fiyat ve müşteri azalır.</summary>
        DemandDrop,

        /// <summary>Piyasayı etkilemeyen haber.</summary>
        Neutral,
    }

    /// <summary>Paranın sistemde doğduğu ve yok olduğu yerler.</summary>
    public enum MoneyFlow
    {
        StartingGrant,
        CustomerSale,
        OrderReward,
        WholesalePurchase,
        ListingFee,
        BrandFee,
        Production,
        Tax,
        CollectiblePurchase,
        SeasonReset,
        SideGame,
        VillageSale,
    }

    public sealed class ProductState
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public ProductCategory Category { get; set; }
        public decimal BasePrice { get; set; }
        public decimal CurrentPrice { get; set; }

        /// <summary>
        /// Fiyatın yuvarlanmamış hâli. 20 Yawa'lık ekmek saatte %1 oynayınca tam sayı hiç değişmezdi; küçük
        /// hareketler burada birikir. Eski kayıtta 0'dır.
        /// </summary>
        public decimal ExactPrice { get; set; }

        /// <summary>Toptancının bu sabah yazdığı, gün boyu değişmeyen fiyat. Temel ürün dışında 0.</summary>
        public decimal WholesalePrice { get; set; }

        /// <summary>Temel üründe tüccar başına, marka ürününde toplam günlük müşteri.</summary>
        public decimal DailyCustomers { get; set; }

        /// <summary>Toptan alımın veya marka üretiminin tüccar başına günlük sınırı.</summary>
        public int DailyQuota { get; set; }

        /// <summary>Marka ürününün kurucusu; diğer ürünlerde null.</summary>
        public string? CreatorId { get; set; }

        public string IconKey { get; set; } = "";
        public decimal RecentSupply { get; set; }
        public decimal RecentDemand { get; set; }

        /// <summary>Saatlik fiyatlar, eskiden yeniye.</summary>
        public List<decimal> PriceHistory { get; set; } = new List<decimal>();
    }

    public sealed class InventoryItem
    {
        public int Quantity { get; set; }

        /// <summary>Ortalama alış maliyeti; kâr ve zarar bununla hesaplanır.</summary>
        public decimal AverageCost { get; set; }
    }

    public sealed class DailyOrder
    {
        public string Id { get; set; } = "";
        public string ProductId { get; set; } = "";
        public int Quantity { get; set; }
        public decimal Reward { get; set; }
        public bool IsCompleted { get; set; }
    }

    public sealed class DreamProgress
    {
        public string DreamId { get; set; } = "";

        /// <summary>Ticaret işlerinin ilerlemesi; anahtar <see cref="Deed.Key"/>.</summary>
        public Dictionary<string, decimal> Done { get; set; } = new Dictionary<string, decimal>();

        /// <summary>Devam dileğinde ürün kimliğine göre verilen adet.</summary>
        public Dictionary<string, int> Given { get; set; } = new Dictionary<string, int>();

        public bool IsCompleted { get; set; }

        /// <summary>Bittiği gün, ilk sezondan sayılır. Eski kayıtta 0'dır; o zaman devamı hemen açılır.</summary>
        public int CompletedOnDay { get; set; }
    }

    /// <summary>Komşu köye giden mal. Fiyatı yola çıkarken kesinleşir, para dönüşte gelir.</summary>
    public sealed class TruckTrip
    {
        public string ProductId { get; set; } = "";
        public int Quantity { get; set; }
        public decimal Amount { get; set; }
        public decimal Cost { get; set; }
        public int DueHour { get; set; }
    }

    /// <summary>Tek ilandan kazanılan en yüksek kâr.</summary>
    public sealed class BestSale
    {
        public string ProductId { get; set; } = "";
        public int Quantity { get; set; }
        public decimal Profit { get; set; }
    }

    public sealed class Trader
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public decimal Balance { get; set; }
        public Dictionary<string, InventoryItem> Inventory { get; set; } = new Dictionary<string, InventoryItem>();

        /// <summary>Bugün toptancıdan alınan veya üretilen adetler.</summary>
        public Dictionary<string, int> QuotaUsedToday { get; set; } = new Dictionary<string, int>();

        /// <summary>Bu sezon alınan koleksiyon ürünleri. Eski sezonunkiler sıralamaya katılmaz.</summary>
        public Dictionary<string, int> CollectiblesBoughtThisSeason { get; set; } = new Dictionary<string, int>();

        public List<DailyOrder> Orders { get; set; } = new List<DailyOrder>();

        /// <summary>Kasabayı açabilir mi? Botlar açamaz; oyuncunun kasabası yalnızca onun emeğiyle canlanır.</summary>
        public bool HasTown { get; set; } = true;

        /// <summary>Kasabalıların hayalleri için yapılanlar. Sezon bitince silinmez; oyunun kalıcı amacı budur.</summary>
        public List<DreamProgress> Dreams { get; set; } = new List<DreamProgress>();

        /// <summary>Bu sezon kasabalılara verilen malların, verildiği andaki piyasa değeri.</summary>
        public decimal DonatedThisSeason { get; set; }

        /// <summary>Bu sezon teslim edilen siparişlerin ödül toplamı.</summary>
        public decimal OrdersThisSeason { get; set; }

        public int GoodsGivenThisSeason { get; set; }
        public int OrderCountThisSeason { get; set; }
        public List<string> DreamsThisSeason { get; set; } = new List<string>();
        public BestSale? BestSaleThisSeason { get; set; }

        /// <summary>Açılmış yerlerin bugün kaç kez çalıştığı, hayal kimliğine göre.</summary>
        public Dictionary<string, int> WorkUsedToday { get; set; } = new Dictionary<string, int>();

        /// <summary>Bugün santralden aranıp fiyatı indirilen mallar.</summary>
        public List<string> WholesaleDeals { get; set; } = new List<string>();

        /// <summary>El ilanları bu saate kadar müşteri getirir; sezon başında -1.</summary>
        public int FlyersUntilHour { get; set; } = -1;

        public List<TruckTrip> Trips { get; set; } = new List<TruckTrip>();

        /// <summary>Oyun kapalıyken satış hakkının bugün kullanılan payı, 0 ile 1 arası.</summary>
        public decimal AwayShareUsedToday { get; set; }

        /// <summary>Bugün yan oyundan kazanılan para; günlük sınır bununla uygulanır.</summary>
        public decimal SideGameEarnedToday { get; set; }

        /// <summary>Bitirilen yan oyun sayısı; sıradaki elin tohumunu belirler.</summary>
        public int SideGamesPlayed { get; set; }
    }

    public sealed class Listing
    {
        public string Id { get; set; } = "";
        public string SellerId { get; set; } = "";
        public string ProductId { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitCost { get; set; }
        public decimal UnitFee { get; set; }
        public int CreatedAtHour { get; set; }

        /// <summary>Bu ilandan şimdiye kadar satılan adet ve kâr; sezonun en iyi satışı bununla bulunur.</summary>
        public int SoldQuantity { get; set; }
        public decimal EarnedProfit { get; set; }
    }

    /// <summary>Yanıt bekleyen teklif. Sonuçlanınca listeden çıkar.</summary>
    public sealed class Offer
    {
        public string Id { get; set; } = "";
        public string ListingId { get; set; } = "";
        public string BuyerId { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public int CreatedAtHour { get; set; }
    }

    public sealed class Comment
    {
        public string Id { get; set; } = "";
        public string ListingId { get; set; } = "";
        public string AuthorId { get; set; } = "";
        public string Text { get; set; } = "";

        /// <summary>Yanıtladığı yorum; ilk yorumda null.</summary>
        public string? ReplyToId { get; set; }

        public int CreatedAtHour { get; set; }
    }

    public sealed class FollowLink
    {
        public string FollowerId { get; set; } = "";
        public string FollowedId { get; set; } = "";
    }

    /// <summary>
    /// Henüz gerçekleşmemiş haber. Gerçekleşip gerçekleşmeyeceği ancak süresi dolunca belli olur;
    /// kayıtta yanıt durmaz.
    /// </summary>
    public sealed class Rumor
    {
        public string Id { get; set; } = "";
        public string ProductId { get; set; } = "";
        public NewsKind Kind { get; set; }

        /// <summary>Söyleyen kasabalı; çarşı dedikodusunda boş.</summary>
        public string SourceName { get; set; } = "";

        /// <summary>Söyleyenin haklı çıkma ihtimali; oyuncuya da gösterilir.</summary>
        public decimal Reliability { get; set; }

        public int StartHour { get; set; }
        public int DueHour { get; set; }
    }

    public sealed class NewsItem
    {
        public string Id { get; set; } = "";
        public string Headline { get; set; } = "";
        public string? ProductId { get; set; }
        public NewsKind Kind { get; set; }

        /// <summary>Etkinin büyüklüğü, 0.25 = %25. Yönü <see cref="Kind"/> belirler.</summary>
        public decimal Impact { get; set; }

        public int StartHour { get; set; }

        /// <summary>0 ise olağan haber süresi.</summary>
        public int DurationHours { get; set; }
    }

    public sealed class SeasonStanding
    {
        public int Rank { get; set; }
        public string TraderId { get; set; } = "";
        public string TraderName { get; set; } = "";

        /// <summary>Sevgi puanı: ticaret, bağış ve teslim edilen siparişler birlikte.</summary>
        public decimal Score { get; set; }
    }

    public sealed class SeasonResult
    {
        public int SeasonNumber { get; set; }
        public List<SeasonStanding> Standings { get; set; } = new List<SeasonStanding>();

        /// <summary>Eski kayıttaki sezonlarda boştur.</summary>
        public List<SeasonRecap> Recaps { get; set; } = new List<SeasonRecap>();
    }

    /// <summary>Bir tüccarın sezonu ve sezon bitince elinden çıkanlar.</summary>
    public sealed class SeasonRecap
    {
        public string TraderId { get; set; } = "";
        public BestSale? BestSale { get; set; }
        public int GoodsGiven { get; set; }
        public int OrdersDelivered { get; set; }
        public List<string> CompletedDreamIds { get; set; } = new List<string>();
        public decimal ResetBalance { get; set; }
        public int ResetGoods { get; set; }
    }

    /// <summary>Oyunun kaydedilen bütün ekonomi durumu.</summary>
    public sealed class EconomyState
    {
        public int SeasonNumber { get; set; } = 1;

        /// <summary>Sezonun başından beri geçen oyun saati.</summary>
        public int Hour { get; set; }

        public ulong RandomState { get; set; }
        public long NextId { get; set; } = 1;
        public List<ProductState> Products { get; set; } = new List<ProductState>();
        public List<Trader> Traders { get; set; } = new List<Trader>();
        public List<Listing> Listings { get; set; } = new List<Listing>();
        public List<Offer> Offers { get; set; } = new List<Offer>();
        public List<Comment> Comments { get; set; } = new List<Comment>();

        /// <summary>Sezonlar arasında korunur.</summary>
        public List<FollowLink> Follows { get; set; } = new List<FollowLink>();

        public List<Rumor> Rumors { get; set; } = new List<Rumor>();
        public List<NewsItem> News { get; set; } = new List<NewsItem>();
        public List<SeasonResult> PastSeasons { get; set; } = new List<SeasonResult>();

        /// <summary>Giren para artı, çıkan para eksi. Toplamı her zaman bakiyelerin toplamına eşittir.</summary>
        public Dictionary<MoneyFlow, decimal> MoneyFlows { get; set; } = new Dictionary<MoneyFlow, decimal>();
    }
}

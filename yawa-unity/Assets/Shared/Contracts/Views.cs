using System;
using System.Collections.Generic;

namespace Yawa.Shared.Contracts
{
    public enum ProductKind
    {
        Standard,
        Brand,
        Collection,
    }

    /// <summary>Ürünün kaynağından alınabildiği fiyat ve bugün kalan adet.</summary>
    public sealed class SupplyOffer
    {
        public SupplyOffer(decimal unitPrice, int remainingQuantity)
        {
            UnitPrice = unitPrice;
            RemainingQuantity = remainingQuantity;
        }

        public decimal UnitPrice { get; }

        public int RemainingQuantity { get; }
    }

    public sealed class ProductView
    {
        /// <summary>Değişim yüzdesi son bir oyun gününe bakar; saatlik oynama okunamayacak kadar küçüktür.</summary>
        private const int ChangeWindowHours = 24;

        public ProductView(
            string id,
            string name,
            string iconKey,
            ProductKind kind,
            IReadOnlyList<decimal> priceHistory,
            SupplyOffer? supply,
            int marketSupply = 0,
            int dailyDemand = 0)
        {
            if (priceHistory.Count == 0)
            {
                throw new ArgumentException("Fiyat geçmişi en az bir değer içermeli.", nameof(priceHistory));
            }

            Id = id;
            Name = name;
            IconKey = iconKey;
            Kind = kind;
            PriceHistory = priceHistory;
            Supply = supply;
            MarketSupply = marketSupply;
            DailyDemand = dailyDemand;
        }

        public string Id { get; }

        public string Name { get; }

        public string IconKey { get; }

        public ProductKind Kind { get; }

        /// <summary>Eskiden yeniye gerçek saatlik fiyatlar.</summary>
        public IReadOnlyList<decimal> PriceHistory { get; }

        /// <summary>Oyuncu bu ürünü kaynağından alamıyorsa null.</summary>
        public SupplyOffer? Supply { get; }

        /// <summary>Arz: tezgâhlarda duran toplam adet.</summary>
        public int MarketSupply { get; }

        /// <summary>Talep: bir günde beklenen müşteri.</summary>
        public int DailyDemand { get; }

        public decimal CurrentPrice => PriceHistory[PriceHistory.Count - 1];

        public decimal ChangeRatio
        {
            get
            {
                decimal previous = PriceHistory[Math.Max(0, PriceHistory.Count - 1 - ChangeWindowHours)];
                return previous == 0m ? 0m : (CurrentPrice - previous) / previous;
            }
        }
    }

    public sealed class ListingView
    {
        public ListingView(string id, string productId, string sellerName, int quantity, decimal unitPrice, bool isMine, int hoursOld = 0)
        {
            Id = id;
            ProductId = productId;
            SellerName = sellerName;
            Quantity = quantity;
            UnitPrice = unitPrice;
            IsMine = isMine;
            HoursOld = hoursOld;
        }

        public string Id { get; }

        public string ProductId { get; }

        public string SellerName { get; }

        /// <summary>İlan açılalı geçen oyun saati.</summary>
        public int HoursOld { get; }

        public int Quantity { get; }

        public decimal UnitPrice { get; }

        public bool IsMine { get; }
    }

    public sealed class OrderView
    {
        public OrderView(string id, string productId, int quantity, decimal reward, bool isCompleted)
        {
            Id = id;
            ProductId = productId;
            Quantity = quantity;
            Reward = reward;
            IsCompleted = isCompleted;
        }

        public string Id { get; }

        public string ProductId { get; }

        public int Quantity { get; }

        public decimal Reward { get; }

        public bool IsCompleted { get; }
    }

    public sealed class InventoryView
    {
        public InventoryView(string productId, int quantity, decimal averageCost)
        {
            ProductId = productId;
            Quantity = quantity;
            AverageCost = averageCost;
        }

        public string ProductId { get; }

        public int Quantity { get; }

        /// <summary>Kâr ve zarar tepkisi bu değere göre verilir.</summary>
        public decimal AverageCost { get; }
    }

    public sealed class TraderView
    {
        public TraderView(string id, string name, decimal totalAssets, bool isFollowed, bool isMe, bool isFollower)
        {
            Id = id;
            Name = name;
            TotalAssets = totalAssets;
            IsFollowed = isFollowed;
            IsMe = isMe;
            IsFollower = isFollower;
        }

        public string Id { get; }

        public string Name { get; }

        public decimal TotalAssets { get; }

        public bool IsFollowed { get; }

        public bool IsMe { get; }

        /// <summary>Bu tüccar oyuncuyu takip ediyor mu?</summary>
        public bool IsFollower { get; }
    }

    public enum PriceTrend
    {
        None,
        Rising,
        Falling,
    }

    public sealed class NewsView
    {
        public NewsView(string headline, string productId, PriceTrend trend)
        {
            Headline = headline;
            ProductId = productId;
            Trend = trend;
        }

        public string Headline { get; }

        /// <summary>Haberin ürünü; genel haberse boş.</summary>
        public string ProductId { get; }

        public PriceTrend Trend { get; }
    }

    /// <summary>Süreler oyun zamanıdır, gerçek saat değil.</summary>
    public sealed class SeasonView
    {
        public SeasonView(int number, int day, int dayCount, int hoursLeft, int hourCount, bool isShowcaseOpen)
        {
            if (hourCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(hourCount), "Sezon en az bir saat sürmeli.");
            }

            Number = number;
            Day = day;
            DayCount = dayCount;
            Remaining = TimeSpan.FromHours(Math.Max(0, hoursLeft));
            Progress = Math.Min(1f, Math.Max(0f, 1f - (hoursLeft / (float)hourCount)));
            IsShowcaseOpen = isShowcaseOpen;
        }

        public int Number { get; }

        public int Day { get; }

        public int DayCount { get; }

        public TimeSpan Remaining { get; }

        public float Progress { get; }

        public bool IsShowcaseOpen { get; }
    }

    public sealed class BrandTerms
    {
        public BrandTerms(decimal requiredBalance, decimal cost, decimal minPrice, decimal maxPrice)
        {
            RequiredBalance = requiredBalance;
            Cost = cost;
            MinPrice = minPrice;
            MaxPrice = maxPrice;
        }

        public decimal RequiredBalance { get; }

        public decimal Cost { get; }

        public decimal MinPrice { get; }

        public decimal MaxPrice { get; }
    }
}

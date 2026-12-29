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

    public sealed class ProductView
    {
        public ProductView(string id, string name, ProductKind kind, decimal basePrice, IReadOnlyList<decimal> priceHistory)
        {
            if (priceHistory.Count == 0)
            {
                throw new ArgumentException("Fiyat geçmişi en az bir değer içermeli.", nameof(priceHistory));
            }

            Id = id;
            Name = name;
            Kind = kind;
            BasePrice = basePrice;
            PriceHistory = priceHistory;
        }

        public string Id { get; }

        public string Name { get; }

        public ProductKind Kind { get; }

        public decimal BasePrice { get; }

        /// <summary>Eskiden yeniye gerçek fiyatlar. Taslaktaki rastgele üretilen grafik taşınmadı.</summary>
        public IReadOnlyList<decimal> PriceHistory { get; }

        public decimal CurrentPrice => PriceHistory[PriceHistory.Count - 1];

        public decimal ChangeRatio
        {
            get
            {
                decimal previous = PriceHistory.Count > 1 ? PriceHistory[PriceHistory.Count - 2] : CurrentPrice;
                return previous == 0m ? 0m : (CurrentPrice - previous) / previous;
            }
        }
    }

    public sealed class ListingView
    {
        public ListingView(string id, string productId, string sellerName, decimal price, bool isMine)
        {
            Id = id;
            ProductId = productId;
            SellerName = sellerName;
            Price = price;
            IsMine = isMine;
        }

        public string Id { get; }

        public string ProductId { get; }

        public string SellerName { get; }

        public decimal Price { get; }

        public bool IsMine { get; }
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
        public TraderView(string id, string name, decimal totalAssets, bool isFollowed, bool isMe)
        {
            Id = id;
            Name = name;
            TotalAssets = totalAssets;
            IsFollowed = isFollowed;
            IsMe = isMe;
        }

        public string Id { get; }

        public string Name { get; }

        public decimal TotalAssets { get; }

        public bool IsFollowed { get; }

        public bool IsMe { get; }
    }

    public sealed class NewsView
    {
        public NewsView(string headline, string productId, bool isPriceRising)
        {
            Headline = headline;
            ProductId = productId;
            IsPriceRising = isPriceRising;
        }

        public string Headline { get; }

        public string ProductId { get; }

        public bool IsPriceRising { get; }
    }

    public sealed class SeasonView
    {
        public SeasonView(DateTimeOffset startsAt, DateTimeOffset endsAt, DateTimeOffset now, bool isShowcaseOpen)
        {
            if (endsAt <= startsAt)
            {
                throw new ArgumentException("Sezon bitişi başlangıçtan sonra olmalı.", nameof(endsAt));
            }

            EndsAt = endsAt;
            IsShowcaseOpen = isShowcaseOpen;
            Remaining = endsAt > now ? endsAt - now : TimeSpan.Zero;
            double elapsed = (now - startsAt).TotalSeconds / (endsAt - startsAt).TotalSeconds;
            Progress = (float)Math.Min(1d, Math.Max(0d, elapsed));
        }

        public DateTimeOffset EndsAt { get; }

        public bool IsShowcaseOpen { get; }

        public TimeSpan Remaining { get; }

        public float Progress { get; }
    }

    public sealed class BrandTerms
    {
        public BrandTerms(decimal requiredBalance, decimal cost)
        {
            RequiredBalance = requiredBalance;
            Cost = cost;
        }

        public decimal RequiredBalance { get; }

        public decimal Cost { get; }
    }
}

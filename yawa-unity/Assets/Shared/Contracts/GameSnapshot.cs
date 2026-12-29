using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Shared.Contracts
{
    /// <summary>Ekranların çizdiği değişmez anlık görüntü.</summary>
    public sealed class GameSnapshot
    {
        public GameSnapshot(
            string playerName,
            decimal balance,
            decimal listingFee,
            BrandTerms brandTerms,
            SeasonView season,
            IReadOnlyList<ProductView> products,
            IReadOnlyList<ListingView> listings,
            IReadOnlyList<InventoryView> inventory,
            IReadOnlyList<TraderView> traders,
            IReadOnlyList<NewsView> news)
        {
            PlayerName = playerName;
            Balance = balance;
            ListingFee = listingFee;
            BrandTerms = brandTerms;
            Season = season;
            Products = products;
            Listings = listings;
            Inventory = inventory;
            Traders = traders;
            News = news;
        }

        public string PlayerName { get; }

        public decimal Balance { get; }

        public decimal ListingFee { get; }

        public BrandTerms BrandTerms { get; }

        public SeasonView Season { get; }

        public IReadOnlyList<ProductView> Products { get; }

        public IReadOnlyList<ListingView> Listings { get; }

        public IReadOnlyList<InventoryView> Inventory { get; }

        public IReadOnlyList<TraderView> Traders { get; }

        public IReadOnlyList<NewsView> News { get; }

        public decimal InventoryValue => Inventory.Sum(item => item.Quantity * (FindProduct(item.ProductId)?.CurrentPrice ?? 0m));

        public decimal TotalAssets => Balance + InventoryValue;

        public ProductView? FindProduct(string productId) => Products.FirstOrDefault(product => product.Id == productId);

        public int GetQuantity(string productId) =>
            Inventory.FirstOrDefault(item => item.ProductId == productId)?.Quantity ?? 0;
    }
}

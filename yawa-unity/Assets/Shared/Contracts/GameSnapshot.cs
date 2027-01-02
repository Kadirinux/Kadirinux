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
            decimal totalAssets,
            BrandTerms brandTerms,
            SeasonView season,
            IReadOnlyList<ProductView> products,
            IReadOnlyList<ListingView> listings,
            IReadOnlyList<InventoryView> inventory,
            IReadOnlyList<OrderView> orders,
            IReadOnlyList<TraderView> traders,
            IReadOnlyList<NewsView> news,
            IReadOnlyList<OfferView> offers,
            IReadOnlyList<CommentView> comments,
            SideGameView sideGame,
            IReadOnlyList<DreamView>? dreams = null,
            IReadOnlyList<RumorView>? rumors = null,
            StorageView? storage = null,
            PointsView? points = null)
        {
            PlayerName = playerName;
            Balance = balance;
            TotalAssets = totalAssets;
            BrandTerms = brandTerms;
            Season = season;
            Products = products;
            Listings = listings;
            Inventory = inventory;
            Orders = orders;
            Traders = traders;
            News = news;
            Offers = offers;
            Comments = comments;
            SideGame = sideGame;
            Dreams = dreams ?? System.Array.Empty<DreamView>();
            Rumors = rumors ?? System.Array.Empty<RumorView>();
            Storage = storage ?? new StorageView(0, 0, 0);
            Points = points ?? new PointsView(0m, 0m, 0m);
        }

        public string PlayerName { get; }

        /// <summary>Kasabalıların hayalleri, açılma sırasıyla.</summary>
        public IReadOnlyList<DreamView> Dreams { get; }

        /// <summary>Yeniden eskiye sıralı, henüz sonuçlanmamış söylentiler.</summary>
        public IReadOnlyList<RumorView> Rumors { get; }

        public StorageView Storage { get; }

        public PointsView Points { get; }

        public decimal Balance { get; }

        /// <summary>Nakit, depo ve tezgâhtaki mallar.</summary>
        public decimal TotalAssets { get; }

        public BrandTerms BrandTerms { get; }

        public SeasonView Season { get; }

        public IReadOnlyList<ProductView> Products { get; }

        public IReadOnlyList<ListingView> Listings { get; }

        public IReadOnlyList<InventoryView> Inventory { get; }

        public IReadOnlyList<OrderView> Orders { get; }

        public IReadOnlyList<TraderView> Traders { get; }

        public IReadOnlyList<NewsView> News { get; }

        /// <summary>Yalnızca oyuncunun aldığı ve verdiği teklifler.</summary>
        public IReadOnlyList<OfferView> Offers { get; }

        public IReadOnlyList<CommentView> Comments { get; }

        public SideGameView SideGame { get; }

        public decimal InventoryValue => Inventory.Sum(item => item.Quantity * (FindProduct(item.ProductId)?.CurrentPrice ?? 0m));

        /// <summary>Oyuncuyu takip eden tüccar sayısı.</summary>
        public int FollowerCount => Traders.Count(trader => trader.IsFollower);

        public ProductView? FindProduct(string productId) => Products.FirstOrDefault(product => product.Id == productId);

        public int GetQuantity(string productId) =>
            Inventory.FirstOrDefault(item => item.ProductId == productId)?.Quantity ?? 0;
    }
}

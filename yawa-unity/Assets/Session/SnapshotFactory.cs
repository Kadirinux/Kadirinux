using System.Collections.Generic;
using System.Linq;
using Yawa.Economy;
using Yawa.Shared.Contracts;

namespace Yawa.Session
{
    /// <summary>Değişebilen ekonomi durumunu ekranlar için değişmez kopyaya çevirir.</summary>
    internal static class SnapshotFactory
    {
        public static GameSnapshot Create(SinglePlayerWorld world, ICollection<string> followedTraderIds, IEnumerable<string> followerIds)
        {
            EconomyEngine engine = world.Engine;
            EconomyConfig config = engine.Config;
            Trader player = world.Player;
            return new GameSnapshot(
                player.Name,
                player.Balance,
                engine.GetSeasonScore(player),
                new BrandTerms(config.BrandRequiredBalance, config.BrandFee, config.MinBrandPrice, config.MaxBrandPrice),
                new SeasonView(
                    engine.State.SeasonNumber,
                    engine.Day,
                    config.SeasonDays,
                    engine.HoursUntilSeasonEnd,
                    config.SeasonHours,
                    engine.IsCollectibleWindowOpen),
                engine.State.Products.Select(product => CreateProduct(engine, player, product)).ToList(),
                engine.State.Listings.Select(listing => CreateListing(engine, listing)).ToList(),
                player.Inventory.Select(entry => new InventoryView(entry.Key, entry.Value.Quantity, entry.Value.AverageCost)).ToList(),
                player.Orders.Select(order => new OrderView(order.Id, order.ProductId, order.Quantity, order.Reward, order.IsCompleted)).ToList(),
                engine.GetLeaderboard().Select(standing => CreateTrader(standing, followedTraderIds, followerIds)).ToList(),
                Enumerable.Reverse(engine.State.News).Select(CreateNews).ToList());
        }

        private static ProductView CreateProduct(EconomyEngine engine, Trader player, ProductState product) => new ProductView(
            product.Id,
            product.Name,
            product.IconKey,
            GetKind(product.Category),
            product.PriceHistory.ToArray(),
            CreateSupply(engine, player, product));

        private static SupplyOffer? CreateSupply(EconomyEngine engine, Trader player, ProductState product)
        {
            switch (product.Category)
            {
                case ProductCategory.Basic:
                    return new SupplyOffer(engine.GetWholesalePrice(product), engine.GetRemainingQuota(player, product));
                case ProductCategory.Brand when product.CreatorId == player.Id:
                    return new SupplyOffer(engine.GetProductionCost(product), engine.GetRemainingQuota(player, product));
                case ProductCategory.Collectible when engine.IsCollectibleWindowOpen:
                    return new SupplyOffer(product.CurrentPrice, 1);
                default:
                    return null;
            }
        }

        private static ProductKind GetKind(ProductCategory category) => category switch
        {
            ProductCategory.Brand => ProductKind.Brand,
            ProductCategory.Collectible => ProductKind.Collection,
            _ => ProductKind.Standard,
        };

        private static ListingView CreateListing(EconomyEngine engine, Listing listing) => new ListingView(
            listing.Id,
            listing.ProductId,
            engine.FindTrader(listing.SellerId)?.Name ?? "Tüccar",
            listing.Quantity,
            listing.UnitPrice,
            listing.SellerId == SinglePlayerWorld.PLAYER_ID);

        private static TraderView CreateTrader(SeasonStanding standing, ICollection<string> followedTraderIds, IEnumerable<string> followerIds) => new TraderView(
            standing.TraderId,
            standing.TraderName,
            standing.Score,
            followedTraderIds.Contains(standing.TraderId),
            standing.TraderId == SinglePlayerWorld.PLAYER_ID,
            followerIds.Contains(standing.TraderId));

        private static NewsView CreateNews(NewsItem news) =>
            new NewsView(news.Headline, news.ProductId ?? string.Empty, GetTrend(news.Kind));

        private static PriceTrend GetTrend(NewsKind kind) => kind switch
        {
            NewsKind.Scarcity => PriceTrend.Rising,
            NewsKind.DemandBoom => PriceTrend.Rising,
            NewsKind.Glut => PriceTrend.Falling,
            NewsKind.DemandDrop => PriceTrend.Falling,
            _ => PriceTrend.None,
        };
    }
}

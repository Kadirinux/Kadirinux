using System;
using System.Collections.Generic;
using System.Linq;
using Yawa.Online.Wire;
using Yawa.Shared.Contracts;

namespace Yawa.Online
{
    /// <summary>Sunucunun görüntüsünü ekranların bildiği değişmez kopyaya çevirir.</summary>
    internal static class OnlineSnapshotFactory
    {
        private const decimal HoursPerDay = 24m;

        public static GameSnapshot CreateGame(SnapshotReply reply) => new GameSnapshot(
            reply.Me.Name,
            reply.Me.Balance,
            reply.Me.TotalAssets,
            new BrandTerms(reply.Settings.BrandRequiredBalance, reply.Settings.BrandFee, reply.Settings.MinBrandPrice, reply.Settings.MaxBrandPrice),
            CreateSeason(reply.Season),
            reply.Products.Select(CreateProduct).ToList(),
            reply.Listings.Select(listing => new ListingView(
                listing.Id,
                listing.ProductId,
                listing.SellerName,
                listing.Quantity,
                listing.UnitPrice,
                listing.SellerId == reply.Me.Id)).ToList(),
            reply.Inventory.Select(item => new InventoryView(item.ProductId, item.Quantity, item.AverageCost)).ToList(),
            reply.Orders.Select(order => new OrderView(order.Id, order.ProductId, order.Quantity, order.Reward, order.IsCompleted)).ToList(),
            reply.Traders.Select(trader => new TraderView(
                trader.Id,
                trader.Name,
                trader.TotalAssets,
                trader.IsFollowed,
                trader.Id == reply.Me.Id,
                trader.IsFollower)).ToList(),
            reply.News.Select(news => new NewsView(news.Headline, news.ProductId, GetTrend(news.Kind))).ToList(),
            reply.Offers.Select(offer => new OfferView(
                offer.Id,
                offer.ListingId,
                offer.ProductId,
                offer.BuyerName,
                offer.SellerName,
                offer.Quantity,
                offer.UnitPrice,
                offer.IsMine,
                offer.HoursLeft)).ToList(),
            reply.Comments.Select(comment => new CommentView(
                comment.Id,
                comment.ListingId,
                comment.AuthorName,
                comment.Text,
                comment.ReplyToId,
                comment.AuthorId == reply.Me.Id)).ToList(),
            new SideGameView(reply.SideGame.Seed, reply.SideGame.Remaining, reply.SideGame.Limit));

        public static OnlineSnapshot CreateOnline(SnapshotReply reply) => new OnlineSnapshot(
            reply.Me.Rank,
            reply.Me.IsNew,
            reply.Listings.ToDictionary(listing => listing.Id, listing => listing.SellerId),
            reply.Comments.ToDictionary(comment => comment.Id, comment => comment.AuthorId),
            new HashSet<string>(reply.Traders.Where(trader => trader.IsBlocked).Select(trader => trader.Id)));

        private static SeasonView CreateSeason(SeasonRow season)
        {
            int dayCount = Math.Max(1, (int)Math.Ceiling(season.HoursTotal / HoursPerDay));
            int day = Math.Min(dayCount, (int)(season.HoursPassed / HoursPerDay) + 1);
            return new SeasonView(
                season.Number,
                day,
                dayCount,
                (int)Math.Ceiling(season.HoursTotal - season.HoursPassed),
                Math.Max(1, (int)Math.Ceiling(season.HoursTotal)),
                season.IsShowcaseOpen);
        }

        private static ProductView CreateProduct(ProductRow product)
        {
            // Son nokta her zaman geçerli fiyattır; ekranlar fiyatı buradan okur.
            List<decimal> history = product.History;
            if (history.Count == 0 || history[history.Count - 1] != product.Price)
            {
                history = history.Append(product.Price).ToList();
            }

            return new ProductView(
                product.Id,
                product.Name,
                product.IconKey,
                GetKind(product.Category),
                history,
                product.SupplyPrice.HasValue ? new SupplyOffer(product.SupplyPrice.Value, product.SupplyLeft) : null,
                product.MarketSupply,
                product.DailyDemand);
        }

        private static ProductKind GetKind(string category) => category switch
        {
            "brand" => ProductKind.Brand,
            "collectible" => ProductKind.Collection,
            _ => ProductKind.Standard,
        };

        private static PriceTrend GetTrend(string newsKind) => newsKind switch
        {
            "scarcity" => PriceTrend.Rising,
            "demand_boom" => PriceTrend.Rising,
            "glut" => PriceTrend.Falling,
            "demand_drop" => PriceTrend.Falling,
            _ => PriceTrend.None,
        };
    }
}

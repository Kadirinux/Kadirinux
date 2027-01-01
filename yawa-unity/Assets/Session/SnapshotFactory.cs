using System.Collections.Generic;
using System.Linq;
using Yawa.Economy;
using Yawa.Shared.Contracts;

namespace Yawa.Session
{
    /// <summary>Değişebilen ekonomi durumunu ekranlar için değişmez kopyaya çevirir.</summary>
    internal static class SnapshotFactory
    {
        public static GameSnapshot Create(SinglePlayerWorld world)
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
                engine.GetLeaderboard().Select(standing => CreateTrader(engine, standing)).ToList(),
                Enumerable.Reverse(engine.State.News).Select(CreateNews).ToList(),
                CreateOffers(engine),
                engine.State.Comments.Select(comment => CreateComment(engine, comment)).ToList(),
                new SideGameView(engine.GetSideGameSeed(player), engine.GetSideGameRemaining(player), engine.GetSideGameDailyLimit(player)),
                config.Dreams.Concat(config.Chapters).Select(dream => CreateDream(engine, player, dream)).ToList(),
                Enumerable.Reverse(engine.State.Rumors).Select(rumor => CreateRumor(engine, rumor)).ToList(),
                new StorageView(engine.GetUsedStorage(player), engine.GetStorageCapacity(player), config.StoragePerDream),
                new PointsView(engine.GetTradePoints(player), engine.GetDonationPoints(player), engine.GetOrderPoints(player)));
        }

        private static DreamView CreateDream(EconomyEngine engine, Trader player, DreamDefinition dream)
        {
            return new DreamView(
                dream.Id,
                dream.PersonName,
                dream.PlaceName,
                CreateWork(engine, player, dream),
                dream.Deeds.Select(deed => new DeedView((DeedViewKind)deed.Kind, deed.ProductId, deed.Target, (int)engine.GetDeedDone(player, dream.Id, deed))).ToList(),
                dream.Needs.Select(need => new DreamNeedView(need.ProductId, need.Quantity, engine.GetDreamGiven(player, dream.Id, need.ProductId))).ToList(),
                engine.IsDreamOpen(player, dream.Id),
                engine.IsDreamCompleted(player, dream.Id),
                dream.PlaceDreamId ?? string.Empty,
                engine.GetDreamPoints(dream));
        }

        private static WorkView CreateWork(EconomyEngine engine, Trader player, DreamDefinition place)
        {
            EconomyConfig config = engine.Config;
            int hour = engine.State.Hour;
            (PlaceWorkKind kind, decimal amount, decimal cost, int hoursLeft) = place.Work switch
            {
                PlaceWork.Bake => (PlaceWorkKind.Bake, config.BakedBreads, 0m, 0),
                PlaceWork.Swap => (PlaceWorkKind.Swap, config.SwapApples, config.SwapBreads, 0),
                PlaceWork.CallWholesaler => (PlaceWorkKind.CallWholesaler, 1m - config.CallPriceRatio, 0m, 0),
                PlaceWork.HandOutFlyers => (PlaceWorkKind.HandOutFlyers, config.FlyerCustomerShare, 0m, System.Math.Max(0, player.FlyersUntilHour - hour)),
                PlaceWork.DeclareDay => (PlaceWorkKind.DeclareDay, config.DeclaredDayImpact, 0m, 0),
                PlaceWork.SendTruck => (PlaceWorkKind.SendTruck, config.VillagePriceRatio - 1m, 0m, player.Trips.Select(trip => trip.DueHour - hour).DefaultIfEmpty(0).Min()),
                PlaceWork.WorkTwice => (PlaceWorkKind.WorkTwice, 0m, 0m, 0),
                _ => (PlaceWorkKind.None, 0m, 0m, 0),
            };
            int usesLeft = engine.GetWorkUsesLeft(player, place);
            return kind == PlaceWorkKind.None ? WorkView.None : new WorkView(
                kind,
                usesLeft,
                amount,
                cost,
                hoursLeft,
                usesLeft == 0 ? new List<WorkChoiceView>() : engine.GetWorkChoices(player, place.Work).Select(product => CreateChoice(engine, player, place.Work, product)).ToList());
        }

        private static WorkChoiceView CreateChoice(EconomyEngine engine, Trader player, PlaceWork work, ProductState product)
        {
            switch (work)
            {
                case PlaceWork.CallWholesaler:
                    return new WorkChoiceView(product.Id, 1, engine.GetWholesalePrice(player, product), engine.GetCallPrice(product));
                case PlaceWork.SendTruck:
                    int load = engine.GetTruckLoad(player, product.Id);
                    return new WorkChoiceView(product.Id, load, product.CurrentPrice * load, engine.GetVillagePrice(product) * load);
                default:
                    return new WorkChoiceView(product.Id, 1, product.CurrentPrice, Money.Round(product.CurrentPrice * (1m + engine.Config.DeclaredDayImpact)));
            }
        }

        private static ProductView CreateProduct(EconomyEngine engine, Trader player, ProductState product) => new ProductView(
            product.Id,
            product.Name,
            product.IconKey,
            GetKind(product.Category),
            product.PriceHistory.ToArray(),
            CreateSupply(engine, player, product),
            engine.GetMarketSupply(product.Id),
            engine.GetDailyDemand(product),
            engine.GetSpace(product.Id));

        private static SupplyOffer? CreateSupply(EconomyEngine engine, Trader player, ProductState product)
        {
            switch (product.Category)
            {
                case ProductCategory.Basic:
                    return new SupplyOffer(engine.GetWholesalePrice(player, product), engine.GetRemainingQuota(player, product));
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
            GetTraderName(engine, listing.SellerId),
            listing.Quantity,
            listing.UnitPrice,
            listing.SellerId == SinglePlayerWorld.PLAYER_ID,
            engine.State.Hour - listing.CreatedAtHour);

        private static TraderView CreateTrader(EconomyEngine engine, SeasonStanding standing) => new TraderView(
            standing.TraderId,
            standing.TraderName,
            engine.GetSeasonScore(engine.FindTrader(standing.TraderId)!),
            engine.IsFollowing(SinglePlayerWorld.PLAYER_ID, standing.TraderId),
            standing.TraderId == SinglePlayerWorld.PLAYER_ID,
            engine.IsFollowing(standing.TraderId, SinglePlayerWorld.PLAYER_ID),
            standing.Score);

        private static List<OfferView> CreateOffers(EconomyEngine engine)
        {
            var views = new List<OfferView>();
            foreach (Offer offer in engine.State.Offers)
            {
                Listing listing = engine.FindListing(offer.ListingId)!;
                bool isMine = offer.BuyerId == SinglePlayerWorld.PLAYER_ID;
                if (isMine || listing.SellerId == SinglePlayerWorld.PLAYER_ID)
                {
                    views.Add(new OfferView(
                        offer.Id,
                        listing.Id,
                        listing.ProductId,
                        GetTraderName(engine, offer.BuyerId),
                        GetTraderName(engine, listing.SellerId),
                        offer.Quantity,
                        offer.UnitPrice,
                        isMine,
                        offer.CreatedAtHour + engine.Config.OfferLifetimeHours - engine.State.Hour));
                }
            }

            return views;
        }

        private static CommentView CreateComment(EconomyEngine engine, Comment comment) => new CommentView(
            comment.Id,
            comment.ListingId,
            GetTraderName(engine, comment.AuthorId),
            comment.Text,
            comment.ReplyToId ?? string.Empty,
            comment.AuthorId == SinglePlayerWorld.PLAYER_ID);

        private static string GetTraderName(EconomyEngine engine, string traderId) => engine.FindTrader(traderId)?.Name ?? "Tüccar";

        private static RumorView CreateRumor(EconomyEngine engine, Rumor rumor) => new RumorView(
            rumor.Id,
            NewsCatalog.Find(rumor.ProductId, rumor.Kind).Rumor,
            rumor.ProductId,
            GetTrend(rumor.Kind),
            rumor.SourceName,
            (int)System.Math.Round(rumor.Reliability * 100m),
            rumor.DueHour - engine.State.Hour);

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

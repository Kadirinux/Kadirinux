using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Yawa.Economy;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Session
{
    /// <summary>Botlarla oynanan yerel ekonomiyi ekranların beklediği arayüze çevirir.</summary>
    public sealed class EconomyGameSession : IGameSession
    {
        /// <summary>
        /// Bir oyun saatinin gerçek süresi. 10 saniyede gün 4 dakika, sezon yaklaşık 2 saat oynanış eder.
        /// Oyun kapalıyken zaman ilerlemez.
        /// </summary>
        public static readonly TimeSpan RealTimePerHour = TimeSpan.FromSeconds(10);

        private readonly SinglePlayerWorld world;
        private readonly HashSet<string> followedTraderIds;
        private readonly FollowerBook followers;
        private TimeSpan unspentTime;

        private EconomyGameSession(SinglePlayerWorld world, IEnumerable<string> followedTraderIds, FollowerBook followers)
        {
            this.world = world;
            this.followedTraderIds = new HashSet<string>(followedTraderIds);
            this.followers = followers;

            // Kurulum sırasında oluşan olaylar oyuncuya haber olarak gösterilmez.
            world.Engine.DrainEvents();
            Current = SnapshotFactory.Create(world, this.followedTraderIds, followers.FollowerIds);
        }

        public event Action? Changed;

        public event Action<SessionNotice>? NoticeRaised;

        public GameSnapshot Current { get; private set; }

        private EconomyEngine Engine => world.Engine;

        public static EconomyGameSession CreateNew(string playerName, ulong seed) =>
            new EconomyGameSession(SinglePlayerWorld.CreateNew(playerName, seed), Array.Empty<string>(), new FollowerBook(Array.Empty<string>(), 0));

        public static EconomyGameSession Load(GameSave save) =>
            new EconomyGameSession(SinglePlayerWorld.Load(save.Economy), save.FollowedTraderIds, new FollowerBook(save.FollowerIds, save.SalesSinceFollower));

        public GameSave CreateSave() => new GameSave
        {
            Economy = Engine.State,
            FollowedTraderIds = followedTraderIds.ToList(),
            FollowerIds = followers.FollowerIds.ToList(),
            SalesSinceFollower = followers.SalesSinceFollower,
        };

        public Task<ActionResult> BuyAsync(string listingId, int quantity)
        {
            string productName = GetProductName(Engine.FindListing(listingId)?.ProductId);
            CommandResult result = Engine.BuyListing(SinglePlayerWorld.PLAYER_ID, listingId, quantity);
            return Complete(result, () => $"{quantity} {productName} depona girdi.");
        }

        public Task<ActionResult> RestockAsync(string productId, int quantity)
        {
            CommandResult result = Engine.FindProduct(productId)?.Category switch
            {
                ProductCategory.Brand => Engine.ProduceBrandProduct(SinglePlayerWorld.PLAYER_ID, productId, quantity),
                ProductCategory.Collectible when quantity == 1 => Engine.BuyCollectible(SinglePlayerWorld.PLAYER_ID, productId),
                ProductCategory.Collectible => CommandResult.Failure(EconomyError.InvalidQuantity),
                _ => Engine.BuyFromWholesaler(SinglePlayerWorld.PLAYER_ID, productId, quantity),
            };
            return Complete(
                result,
                () => $"{quantity} {GetProductName(productId)} depona girdi, {YawaFormat.Money(result.Amount)} ödedin.");
        }

        public Task<ActionResult> CreateListingAsync(string productId, int quantity, decimal unitPrice)
        {
            CommandResult result = Engine.CreateListing(SinglePlayerWorld.PLAYER_ID, productId, quantity, unitPrice);
            if (result.Error == EconomyError.InvalidPrice)
            {
                return Task.FromResult(ActionResult.Failure(DescribePriceRange(productId)));
            }

            return Complete(result, () => $"{quantity} {GetProductName(productId)} tezgâhta.");
        }

        public Task<ActionResult> CancelListingAsync(string listingId) => Complete(
            Engine.CancelListing(SinglePlayerWorld.PLAYER_ID, listingId),
            () => "İlan geri çekildi, mal depoda.");

        public Task<ActionResult> CompleteOrderAsync(string orderId)
        {
            CommandResult result = Engine.CompleteOrder(SinglePlayerWorld.PLAYER_ID, orderId);
            return Complete(result, () => $"Sipariş teslim! {YawaFormat.Money(result.Amount)} kazandın.");
        }

        public Task<ActionResult> CreateBrandAsync(BrandRequest request)
        {
            CommandResult result = Engine.CreateBrand(
                SinglePlayerWorld.PLAYER_ID, request.BrandName, request.ProductName, request.BasePrice, string.Empty);
            if (result.Error == EconomyError.InvalidPrice)
            {
                EconomyConfig config = Engine.Config;
                return Task.FromResult(ActionResult.Failure(
                    $"Taban fiyat {YawaFormat.Amount(config.MinBrandPrice)} ile {YawaFormat.Money(config.MaxBrandPrice)} arasında olmalı."));
            }

            return Complete(result, () => $"{request.BrandName} artık senin markan!");
        }

        public Task<ActionResult> ToggleFollowAsync(string traderId)
        {
            Trader? trader = Engine.FindTrader(traderId);
            if (trader == null || traderId == SinglePlayerWorld.PLAYER_ID)
            {
                return Task.FromResult(ActionResult.Failure("Bu tüccar takip edilemez."));
            }

            bool isFollowing = followedTraderIds.Add(traderId);
            if (!isFollowing)
            {
                followedTraderIds.Remove(traderId);
            }

            Publish();
            return Task.FromResult(ActionResult.Success(
                isFollowing ? $"{trader.Name} takipte." : $"{trader.Name} takipten çıktı."));
        }

        public ListingQuote GetListingQuote(string productId, int quantity, decimal unitPrice)
        {
            ProductState product = Engine.FindProduct(productId)
                ?? throw new ArgumentException($"Bilinmeyen ürün: {productId}", nameof(productId));
            world.Player.Inventory.TryGetValue(productId, out InventoryItem? owned);
            decimal fee = Math.Min(world.Player.Balance, Engine.GetListingFee(quantity, unitPrice));
            decimal profit = ((unitPrice - (owned?.AverageCost ?? 0m)) * quantity) - fee;
            decimal priceRatio = unitPrice / product.CurrentPrice;
            SaleOutlook outlook = priceRatio <= Engine.Config.AlwaysBuyPriceRatio ? SaleOutlook.Quick
                : priceRatio < Engine.Config.NeverBuyPriceRatio ? SaleOutlook.Slow
                : SaleOutlook.Unlikely;
            return new ListingQuote(fee, Math.Round(profit, 2, MidpointRounding.AwayFromZero), outlook);
        }

        public void Tick(TimeSpan elapsed)
        {
            // Telefon uykudan dönünce gelen uzun süre tek saate kırpılır, oyuncu yokken pazar koşmaz.
            unspentTime += elapsed > RealTimePerHour ? RealTimePerHour : elapsed;
            if (unspentTime < RealTimePerHour)
            {
                return;
            }

            unspentTime -= RealTimePerHour;
            world.AdvanceHour();
            Publish();
        }

        private Task<ActionResult> Complete(CommandResult result, Func<string> describeSuccess)
        {
            if (!result.IsSuccess)
            {
                return Task.FromResult(ActionResult.Failure(EconomyMessages.Describe(result.Error)));
            }

            string message = describeSuccess();
            Publish();
            return Task.FromResult(ActionResult.Success(message));
        }

        private void Publish()
        {
            List<SessionNotice> notices = NoticeFactory.Create(world, Engine.DrainEvents()).ToList();
            int profitableSales = notices.Count(notice => notice.Kind == SessionNoticeKind.SoldWithProfit);
            for (int sale = 0; sale < profitableSales; sale++)
            {
                Trader? follower = followers.RecordProfitableSale(Engine.State.Traders);
                if (follower != null)
                {
                    notices.Add(NoticeFactory.CreateFollower(follower.Name));
                }
            }

            Current = SnapshotFactory.Create(world, followedTraderIds, followers.FollowerIds);
            Changed?.Invoke();
            foreach (SessionNotice notice in notices)
            {
                NoticeRaised?.Invoke(notice);
            }
        }

        private string DescribePriceRange(string productId)
        {
            decimal marketPrice = Engine.FindProduct(productId)?.CurrentPrice ?? 0m;
            string min = YawaFormat.Amount(marketPrice * Engine.Config.MinListingPriceRatio);
            string max = YawaFormat.Money(marketPrice * Engine.Config.MaxListingPriceRatio);
            return $"Fiyat {min} ile {max} arasında olmalı.";
        }

        private string GetProductName(string? productId) =>
            productId == null ? "ürün" : Engine.FindProduct(productId)?.Name ?? "ürün";
    }
}

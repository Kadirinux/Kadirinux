using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Yawa.Economy;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;
using Yawa.SideGame.Core;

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

        /// <summary>Oyuncu gelmeden önce tüccarların pazarda geçirdiği oyun saati.</summary>
        public const int OPENING_HOURS = 6;

        private readonly SinglePlayerWorld world;
        private readonly FollowerBook followers;
        private TimeSpan unspentTime;

        private EconomyGameSession(SinglePlayerWorld world, int salesSinceFollower)
        {
            this.world = world;
            followers = new FollowerBook(world.Engine, salesSinceFollower);

            // Kurulum sırasında oluşan olaylar oyuncuya haber olarak gösterilmez.
            world.Engine.DrainEvents();
            Current = SnapshotFactory.Create(world);
        }

        public event Action? Changed;

        public event Action<SessionNotice>? NoticeRaised;

        public event Action<SocialNotice>? SocialRaised;

        public GameSnapshot Current { get; private set; }

        private EconomyEngine Engine => world.Engine;

        public static EconomyGameSession CreateNew(string playerName, ulong seed)
        {
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew(playerName, seed);

            // Tüccarlar tezgâhlarını oyuncudan önce açar; ilk bakışta boş bir pazar görünmesin.
            for (int hour = 0; hour < OPENING_HOURS; hour++)
            {
                world.AdvanceHour();
            }

            PriceStartingGoods(world);
            return new EconomyGameSession(world, 0);
        }

        /// <summary>
        /// Başlangıç malı toptancıdan bugün alınmış sayılır. Piyasa fiyatından yazılırsa kâr bırakan her fiyat
        /// rakiplerinkini aşar ve yeni oyuncu ilk satışını göremez.
        /// </summary>
        private static void PriceStartingGoods(SinglePlayerWorld world)
        {
            foreach (KeyValuePair<string, InventoryItem> goods in world.Player.Inventory)
            {
                goods.Value.AverageCost = world.Engine.GetWholesalePrice(world.Engine.FindProduct(goods.Key)!);
            }
        }

        public static EconomyGameSession Load(GameSave save)
        {
            SinglePlayerWorld world = SinglePlayerWorld.Load(save.Economy);
            foreach (string traderId in save.FollowedTraderIds)
            {
                world.Engine.Follow(SinglePlayerWorld.PLAYER_ID, traderId);
            }

            foreach (string traderId in save.FollowerIds)
            {
                world.Engine.Follow(traderId, SinglePlayerWorld.PLAYER_ID);
            }

            return new EconomyGameSession(world, save.SalesSinceFollower);
        }

        public GameSave CreateSave() => new GameSave
        {
            Economy = Engine.State,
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

            return Complete(result, () => $"{quantity} {GetProductName(productId)} satışta.");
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

            bool isFollowing = !Engine.IsFollowing(SinglePlayerWorld.PLAYER_ID, traderId);
            if (isFollowing)
            {
                Engine.Follow(SinglePlayerWorld.PLAYER_ID, traderId);
            }
            else
            {
                Engine.Unfollow(SinglePlayerWorld.PLAYER_ID, traderId);
            }

            Publish();
            return Task.FromResult(ActionResult.Success(
                isFollowing ? $"{trader.Name} takipte." : $"{trader.Name} takipten çıktı."));
        }

        public Task<ActionResult> MakeOfferAsync(string listingId, int quantity, decimal unitPrice)
        {
            Listing? listing = Engine.FindListing(listingId);
            CommandResult result = Engine.MakeOffer(SinglePlayerWorld.PLAYER_ID, listingId, quantity, unitPrice);
            if (result.Error == EconomyError.InvalidPrice && listing != null)
            {
                return Task.FromResult(ActionResult.Failure(
                    $"Teklif {YawaFormat.Amount(Engine.GetMinOfferPrice(listing))} ile {YawaFormat.Money(listing.UnitPrice)} arasında olmalı."));
            }

            return Complete(result, () => "Teklifin gitti.");
        }

        public Task<ActionResult> AnswerOfferAsync(string offerId, bool isAccepted)
        {
            CommandResult result = isAccepted
                ? Engine.AcceptOffer(SinglePlayerWorld.PLAYER_ID, offerId)
                : Engine.RejectOffer(SinglePlayerWorld.PLAYER_ID, offerId);
            if (result.Error == EconomyError.BuyerCannotPay)
            {
                // Teklif listeden düştü; ekran eski teklifi göstermesin.
                Publish();
            }

            return Complete(result, () => isAccepted ? $"Anlaştınız! {YawaFormat.Money(result.Amount)} kasada." : "Teklifi geri çevirdin.");
        }

        public Task<ActionResult> WithdrawOfferAsync(string offerId) =>
            Complete(Engine.WithdrawOffer(SinglePlayerWorld.PLAYER_ID, offerId), () => "Teklifini geri çektin.");

        public Task<ActionResult> CommentAsync(string listingId, string text, string? replyToId = null) =>
            Complete(Engine.AddComment(SinglePlayerWorld.PLAYER_ID, listingId, text, replyToId), () => "Yorumun yazıldı.");

        public Task<ActionResult> ContributeAsync(string dreamId, string productId, int quantity) => Complete(
            Engine.ContributeToDream(SinglePlayerWorld.PLAYER_ID, dreamId, productId, quantity),
            () => $"{quantity} {GetProductName(productId)} verdin.");

        public Task<ActionResult> FinishSideGameAsync(IReadOnlyList<IReadOnlyList<int>> moves)
        {
            LinkGame? game = LinkGame.Replay(Engine.GetSideGameSeed(world.Player), moves);
            if (game == null || !game.IsFinished)
            {
                return Task.FromResult(ActionResult.Failure("Oyun yarım kalmış, ödül verilemedi."));
            }

            CommandResult result = Engine.RewardSideGame(SinglePlayerWorld.PLAYER_ID, game.Performance);
            return Complete(result, () => result.Amount > 0m
                ? $"{YawaFormat.Money(result.Amount)} harçlık kazandın."
                : "Güzel oyundu! Bugünkü harçlığın dolmuştu.");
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
            IReadOnlyList<EconomyEvent> events = Engine.DrainEvents();
            List<SessionNotice> notices = NoticeFactory.Create(world, events).ToList();
            List<SocialNotice> socialNotices = SocialNoticeFactory.Create(Engine, events).ToList();
            int profitableSales = notices.Count(notice => notice.Kind == SessionNoticeKind.SoldWithProfit);
            for (int sale = 0; sale < profitableSales; sale++)
            {
                Trader? follower = followers.RecordProfitableSale();
                if (follower != null)
                {
                    notices.Add(NoticeFactory.CreateFollower(follower.Name));
                }
            }

            Current = SnapshotFactory.Create(world);
            Changed?.Invoke();
            foreach (SessionNotice notice in notices)
            {
                NoticeRaised?.Invoke(notice);
            }

            foreach (SocialNotice notice in socialNotices)
            {
                SocialRaised?.Invoke(notice);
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

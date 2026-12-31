#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>Bir rakibin ticaret alışkanlıkları.</summary>
    public sealed class BotPersonality
    {
        public BotPersonality(
            string traderId,
            string name,
            decimal activityPerHour,
            decimal askRatio,
            decimal spendRatio,
            decimal newsTrust,
            decimal brandAppetite,
            int maxBrands,
            decimal favoriteBrandPrice,
            string brandProductName)
        {
            TraderId = traderId;
            Name = name;
            ActivityPerHour = activityPerHour;
            AskRatio = askRatio;
            SpendRatio = spendRatio;
            NewsTrust = newsTrust;
            BrandAppetite = brandAppetite;
            MaxBrands = maxBrands;
            FavoriteBrandPrice = favoriteBrandPrice;
            BrandProductName = brandProductName;
        }

        public string TraderId { get; }
        public string Name { get; }

        /// <summary>Bir saat içinde pazara uğrama ihtimali.</summary>
        public decimal ActivityPerHour { get; }

        /// <summary>İstediği fiyatın piyasa fiyatına oranı.</summary>
        public decimal AskRatio { get; }

        /// <summary>Bir uğrayışta harcadığı nakit payı.</summary>
        public decimal SpendRatio { get; }

        /// <summary>Habere göre davranma ihtimali.</summary>
        public decimal NewsTrust { get; }

        /// <summary>Parası yetince marka kurma ihtimali.</summary>
        public decimal BrandAppetite { get; }

        /// <summary>En çok kaç marka kurar; markalar sezonlar boyu kaldığı için rakibin gücünü belirler.</summary>
        public int MaxBrands { get; }

        public decimal FavoriteBrandPrice { get; }
        public string BrandProductName { get; }
    }

    /// <summary>Taslaktaki beş bot, birbirinden ayrılan huylarla.</summary>
    public static class BotRoster
    {
        public static readonly IReadOnlyList<BotPersonality> Default = new[]
        {
            // Sabırlı: az uğrar, pahalıya satar.
            new BotPersonality("bot_kaya", "Kaya", 0.15m, 1.10m, 0.60m, 0.6m, 0.10m, 1, 600m, "Gözlük"),

            // Marka meraklısı.
            new BotPersonality("bot_yildiz", "Yıldız", 0.25m, 1.06m, 0.70m, 0.7m, 0.60m, 3, 1500m, "Akıllı Saat"),

            // Toptancı müdavimi: çok mal alır.
            new BotPersonality("bot_demir", "Demir", 0.25m, 1.03m, 0.90m, 0.4m, 0.10m, 2, 800m, "Kulaklık"),

            // Hızlı: ucuza satar, çabuk döndürür.
            new BotPersonality("bot_akarsu", "Akarsu", 0.35m, 0.97m, 0.80m, 0.6m, 0.05m, 2, 200m, "Meyve Suyu"),

            // Kumarbaz: her habere atlar.
            new BotPersonality("bot_ates", "Ateş", 0.30m, 1.12m, 1.00m, 1.0m, 0.20m, 2, 3000m, "Kaykay"),
        };
    }

    /// <summary>
    /// Botun bir uğrayışı. Yalnızca oyuncunun da kullanabildiği komutları ve bilgileri kullanır,
    /// yani botlar hile yapmaz.
    /// </summary>
    public sealed partial class BotTrader
    {
        private const decimal BARGAIN_RATIO = 0.85m;
        private const decimal GOOD_NEWS_FACTOR = 1.1m;
        private const decimal BAD_NEWS_FACTOR = 0.9m;
        private const decimal STALE_PRICE_RATIO = 1.15m;
        private const decimal BAD_NEWS_DISCOUNT = 0.94m;
        private const int STALE_LISTING_HOURS = 18;
        private const int RESERVED_LISTING_SLOTS = 2;

        // Bu orandan pahalı toptan mal, ilan ücretinden sonra kâr bırakmaz.
        private const decimal WORTHWHILE_COST_RATIO = 0.96m;

        // Acelesi olan rakip malının bir kısmını toptancıdan ucuza bırakır.
        private const decimal CLEARANCE_CHANCE = 0.12m;
        private const decimal MIN_CLEARANCE_RATIO = 0.76m;
        private const decimal MAX_CLEARANCE_RATIO = 0.84m;
        private const int CLEARANCE_SHARE = 3;

        // Kelepiri önce oyuncu görsün: rakipler bu kadar saat bekler.
        private const int BARGAIN_HEAD_START_HOURS = 6;

        private readonly EconomyEngine engine;
        private readonly DeterministicRandom random;

        public BotTrader(EconomyEngine engine, BotPersonality personality, DeterministicRandom random)
        {
            this.engine = engine;
            this.random = random;
            Personality = personality;
        }

        public BotPersonality Personality { get; }

        /// <summary>Huyuna göre bu saat pazara uğrar ya da uğramaz.</summary>
        public void Act()
        {
            if (random.Chance(Personality.ActivityPerHour))
            {
                Visit();
            }
        }

        /// <summary>Tam bir uğrayış: eski ilanı düzelt, mal al, sipariş ver, sat, yatırım yap.</summary>
        public void Visit()
        {
            Trader? trader = engine.FindTrader(Personality.TraderId);
            if (trader == null)
            {
                return;
            }

            bool followsNews = random.Chance(Personality.NewsTrust);
            RemoveStaleListings();
            CompleteReadyOrders(trader);
            Invest(trader);
            BuyMissingOrderGoods(trader);
            CompleteReadyOrders(trader);
            BuyBargains(trader);
            RestockShelf(trader, followsNews);
            ListGoods(trader, followsNews);
            Mingle(trader);
        }

        private void RemoveStaleListings()
        {
            List<Listing> staleListings = engine.State.Listings
                .Where(listing => listing.SellerId == Personality.TraderId && IsStale(listing))
                .ToList();
            foreach (Listing listing in staleListings)
            {
                engine.CancelListing(Personality.TraderId, listing.Id);
            }
        }

        private bool IsStale(Listing listing)
        {
            decimal marketPrice = engine.FindProduct(listing.ProductId)!.CurrentPrice;
            return engine.State.Hour - listing.CreatedAtHour >= STALE_LISTING_HOURS
                && listing.UnitPrice > marketPrice * STALE_PRICE_RATIO;
        }

        private void CompleteReadyOrders(Trader trader)
        {
            foreach (DailyOrder order in trader.Orders.Where(order => !order.IsCompleted).ToList())
            {
                engine.CompleteOrder(trader.Id, order.Id);
            }
        }

        private void BuyMissingOrderGoods(Trader trader)
        {
            foreach (DailyOrder order in trader.Orders.Where(order => !order.IsCompleted))
            {
                int missingQuantity = order.Quantity - GetStock(trader, order.ProductId);
                if (missingQuantity > 0)
                {
                    engine.BuyFromWholesaler(trader.Id, order.ProductId, missingQuantity);
                }
            }
        }

        private void BuyBargains(Trader trader)
        {
            List<Listing> bargains = engine.State.Listings
                .Where(listing => listing.SellerId != trader.Id)
                .Where(listing => engine.FindProduct(listing.ProductId)!.Category != ProductCategory.Collectible)
                .Where(listing => engine.State.Hour - listing.CreatedAtHour >= BARGAIN_HEAD_START_HOURS)
                .Where(listing => listing.UnitPrice <= engine.FindProduct(listing.ProductId)!.CurrentPrice * BARGAIN_RATIO)
                .ToList();
            foreach (Listing bargain in bargains)
            {
                int affordable = (int)(trader.Balance * Personality.SpendRatio / bargain.UnitPrice);
                int quantity = Math.Min(Math.Min(affordable, bargain.Quantity), engine.GetRoomFor(trader, bargain.ProductId));
                if (quantity > 0)
                {
                    engine.BuyListing(trader.Id, bargain.Id, quantity);
                }
            }
        }

        private void RestockShelf(Trader trader, bool followsNews)
        {
            decimal budget = trader.Balance * Personality.SpendRatio;
            bool isShelfEmpty = engine.GetUsedStorage(trader) == 0;

            // Önce kendi markası (kârı yüksek), sonra pahalıdan ucuza.
            IEnumerable<ProductState> shoppingList = engine.State.Products
                .Where(product => product.CreatorId == trader.Id || product.Category == ProductCategory.Basic)
                .OrderByDescending(product => product.CreatorId == trader.Id)
                .ThenByDescending(product => product.CurrentPrice);
            foreach (ProductState product in shoppingList)
            {
                bool isOwnBrand = product.CreatorId == trader.Id;
                decimal newsFactor = followsNews ? engine.GetExpectedFactor(product.Id) : 1m;
                decimal unitCost = isOwnBrand ? engine.GetProductionCost(product) : engine.GetWholesalePrice(product);

                // Tezgâhı bomboş kalan rakip pahalı günde de mal alır; yoksa pazar kapalı görünürdü.
                bool isWorthwhile = isShelfEmpty
                    || unitCost <= product.CurrentPrice * WORTHWHILE_COST_RATIO
                    || newsFactor > GOOD_NEWS_FACTOR;
                if (!isOwnBrand && (newsFactor < BAD_NEWS_FACTOR || !isWorthwhile))
                {
                    continue;
                }

                int targetStock = Math.Max(1, (int)Math.Ceiling(product.DailyCustomers));
                if (newsFactor > GOOD_NEWS_FACTOR)
                {
                    targetStock *= 2;
                }

                int ownedQuantity = GetStock(trader, product.Id) + GetListedQuantity(trader.Id, product.Id);
                int quantity = Math.Min(targetStock - ownedQuantity, engine.GetRemainingQuota(trader, product));
                quantity = Math.Min(quantity, Math.Min((int)(budget / unitCost), engine.GetRoomFor(trader, product.Id)));
                if (quantity <= 0)
                {
                    continue;
                }

                CommandResult result = isOwnBrand
                    ? engine.ProduceBrandProduct(trader.Id, product.Id, quantity)
                    : engine.BuyFromWholesaler(trader.Id, product.Id, quantity);
                budget -= result.Amount;
            }
        }

        private void ListGoods(Trader trader, bool followsNews)
        {
            // İlan hakkı sınırlı olduğu için pahalı mal önce gider. Sözlük sırası kayıttan dönünce
            // değişebilir; kimliğe göre ikinci sıralama aynı kaydın aynı devam etmesini sağlar.
            List<string> productIds = trader.Inventory.Keys
                .OrderByDescending(id => engine.FindProduct(id)!.CurrentPrice)
                .ThenBy(id => id, StringComparer.Ordinal)
                .ToList();
            foreach (string productId in productIds)
            {
                ProductState product = engine.FindProduct(productId)!;
                if (product.Category == ProductCategory.Collectible)
                {
                    continue;
                }

                decimal newsFactor = followsNews ? engine.GetExpectedFactor(productId) : 1m;
                bool isStillRising = product.CurrentPrice < product.BasePrice * newsFactor * BAD_NEWS_DISCOUNT;
                if (newsFactor > GOOD_NEWS_FACTOR && isStillRising)
                {
                    continue; // Fiyat yükselirken malı elinde tutar.
                }

                int openListings = engine.State.Listings.Count(listing => listing.SellerId == trader.Id);
                if (openListings >= engine.Config.MaxListingsPerTrader - RESERVED_LISTING_SLOTS)
                {
                    return;
                }

                decimal askRatio = newsFactor < BAD_NEWS_FACTOR ? BAD_NEWS_DISCOUNT : Personality.AskRatio;
                decimal unitPrice = Money.Round(product.CurrentPrice * askRatio * random.NextBetween(0.98m, 1.02m));
                if (random.Chance(CLEARANCE_CHANCE))
                {
                    int part = Math.Max(1, GetStock(trader, productId) / CLEARANCE_SHARE);
                    PostClearance(product, part);
                }

                engine.CreateListing(trader.Id, productId, GetStock(trader, productId), unitPrice);
            }
        }

        private void PostClearance(ProductState product, int quantity)
        {
            decimal price = Money.Round(product.CurrentPrice * random.NextBetween(MIN_CLEARANCE_RATIO, MAX_CLEARANCE_RATIO));
            engine.CreateListing(Personality.TraderId, product.Id, quantity, price);
        }

        /// <summary>
        /// Tezgâhındaki maldan birkaçını kelepire çevirir. Pazar açılırken kullanılır: oyuncunun gördüğü ilk
        /// ilanların hepsi toptancıdan pahalı olmasın.
        /// </summary>
        public bool TryPostClearance(string productId, int quantity)
        {
            Trader trader = engine.FindTrader(Personality.TraderId)!;
            ProductState product = engine.FindProduct(productId)!;
            Listing? listing = engine.State.Listings.Find(item => item.SellerId == trader.Id && item.ProductId == productId);
            decimal usualPrice = listing?.UnitPrice ?? product.CurrentPrice;
            if (listing != null)
            {
                engine.CancelListing(trader.Id, listing.Id);
            }

            int missing = quantity - GetStock(trader, productId);
            if (missing > 0 && !engine.BuyFromWholesaler(trader.Id, productId, missing).IsSuccess)
            {
                return false;
            }

            PostClearance(product, quantity);
            engine.CreateListing(trader.Id, productId, GetStock(trader, productId), usualPrice);
            return true;
        }

        private void Invest(Trader trader)
        {
            if (engine.IsCollectibleWindowOpen)
            {
                BuyBestCollectible(trader);
                return;
            }

            // Son haftada kurulan marka parasını çıkaramaz.
            bool hasTimeToEarnBack = engine.HoursUntilSeasonEnd > engine.Config.TaxIntervalDays * engine.Config.HoursPerDay;
            int brandCount = engine.State.Products.Count(product => product.CreatorId == trader.Id);
            if (hasTimeToEarnBack
                && brandCount < Personality.MaxBrands
                && trader.Balance >= engine.Config.BrandRequiredBalance
                && random.Chance(Personality.BrandAppetite))
            {
                engine.CreateBrand(
                    trader.Id,
                    $"{Personality.Name} {brandCount + 1}",
                    Personality.BrandProductName,
                    Personality.FavoriteBrandPrice,
                    "brand_default");
            }
        }

        private void BuyBestCollectible(Trader trader)
        {
            ProductState? best = engine.State.Products
                .Where(product => product.Category == ProductCategory.Collectible)
                .Where(product => product.CurrentPrice <= trader.Balance)
                .OrderByDescending(product => product.CurrentPrice)
                .FirstOrDefault();
            if (best != null)
            {
                engine.BuyCollectible(trader.Id, best.Id);
            }
        }

        private int GetListedQuantity(string traderId, string productId) => engine.State.Listings
            .Where(listing => listing.SellerId == traderId && listing.ProductId == productId)
            .Sum(listing => listing.Quantity);

        private static int GetStock(Trader trader, string productId) =>
            trader.Inventory.TryGetValue(productId, out InventoryItem? item) ? item.Quantity : 0;
    }
}

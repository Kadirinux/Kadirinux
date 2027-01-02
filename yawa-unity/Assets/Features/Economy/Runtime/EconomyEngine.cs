#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>
    /// Oyunun ekonomi kuralları. Saat, rastgelelik ve kayıt dışarıdan yönetilir; bu yüzden aynı
    /// sınıf telefonda botlarla da ileride sunucuda da çalışabilir. Eşzamanlı çağrı için kilitlenmemiştir.
    /// </summary>
    public sealed partial class EconomyEngine
    {
        private readonly DeterministicRandom random;
        private readonly List<EconomyEvent> pendingEvents = new List<EconomyEvent>();

        /// <summary>Yeni oyun başlatır.</summary>
        public EconomyEngine(EconomyConfig config, ulong seed)
            : this(config, new EconomyState { RandomState = seed })
        {
        }

        /// <summary>Kayıtlı oyunu sürdürür. Yapılandırmaya sonradan eklenen ürünler kayda işlenir.</summary>
        public EconomyEngine(EconomyConfig config, EconomyState state)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            State = state ?? throw new ArgumentNullException(nameof(state));
            config.Validate();
            random = new DeterministicRandom(state.RandomState);
            AddMissingProducts();
            FillMissingPrices();
        }

        public EconomyConfig Config { get; }

        /// <summary>Okumak ve kaydetmek içindir; doğrudan değiştirilmemelidir.</summary>
        public EconomyState State { get; }

        public int Day => (State.Hour / Config.HoursPerDay) + 1;

        public int HoursUntilSeasonEnd => Config.SeasonHours - State.Hour;

        public bool IsCollectibleWindowOpen => Day > Config.SeasonDays - Config.CollectibleWindowDays;

        /// <summary>Son çağrıdan beri olanları verir ve listeyi boşaltır.</summary>
        public IReadOnlyList<EconomyEvent> DrainEvents()
        {
            EconomyEvent[] drained = pendingEvents.ToArray();
            pendingEvents.Clear();
            return drained;
        }

        public Trader? FindTrader(string traderId) => State.Traders.Find(trader => trader.Id == traderId);

        public ProductState? FindProduct(string productId) => State.Products.Find(product => product.Id == productId);

        public Listing? FindListing(string listingId) => State.Listings.Find(listing => listing.Id == listingId);

        public decimal GetWholesalePrice(ProductState product) => product.WholesalePrice;

        public decimal GetProductionCost(ProductState product) =>
            Money.Round(product.BasePrice * Config.BrandProductionCostRatio);

        /// <summary>Normal ilan ücreti. Bakiyesi yetmeyen satıcıdan yalnızca elindeki kadarı alınır.</summary>
        public decimal GetListingFee(int quantity, decimal unitPrice) =>
            Math.Max(Config.MinListingFee, Money.Round(quantity * unitPrice * Config.ListingFeeRate));

        /// <summary>Bugün toptancıdan alınabilecek veya üretilebilecek kalan adet.</summary>
        public int GetRemainingQuota(Trader trader, ProductState product)
        {
            int quota = product.DailyQuota;
            if (HasActiveNews(product.Id, NewsKind.Scarcity))
            {
                quota = Math.Max(1, (int)(quota * Config.ScarcityQuotaRatio));
            }

            trader.QuotaUsedToday.TryGetValue(product.Id, out int usedQuantity);
            return Math.Max(0, quota - usedQuantity);
        }

        /// <summary>
        /// Sezon sıralamasındaki toplam varlık: nakit, depo ve ilandaki mallar. Eski sezonlardan
        /// kalan koleksiyon sayılmaz, yoksa bir kez taç alan her sezona 15.000 önde başlardı.
        /// </summary>
        public decimal GetSeasonScore(Trader trader)
        {
            decimal score = trader.Balance;
            foreach (KeyValuePair<string, InventoryItem> entry in trader.Inventory)
            {
                score += GetTradableValue(entry.Key, entry.Value.Quantity);
            }

            foreach (Listing listing in State.Listings)
            {
                if (listing.SellerId == trader.Id)
                {
                    score += GetTradableValue(listing.ProductId, listing.Quantity);
                }
            }

            foreach (TruckTrip trip in trader.Trips)
            {
                score += trip.Amount;
            }

            foreach (KeyValuePair<string, int> entry in trader.CollectiblesBoughtThisSeason)
            {
                score += GetProduct(entry.Key).CurrentPrice * entry.Value;
            }

            return Money.Round(score);
        }

        /// <summary>
        /// Kasabanın en sevilen esnafını belirleyen puan. Yalnızca varlık sayılsaydı bağış yapan her zaman
        /// geriye düşerdi.
        /// </summary>
        public decimal GetSeasonPoints(Trader trader) =>
            GetTradePoints(trader) + GetDonationPoints(trader) + GetOrderPoints(trader);

        public decimal GetTradePoints(Trader trader) => Math.Round(GetSeasonScore(trader) / Config.YawaPerPoint);

        public decimal GetDonationPoints(Trader trader) =>
            Math.Round(trader.DonatedThisSeason * Config.DonationPointWeight / Config.YawaPerPoint);

        public decimal GetOrderPoints(Trader trader) =>
            Math.Round(trader.OrdersThisSeason * Config.OrderPointWeight / Config.YawaPerPoint);

        public List<SeasonStanding> GetLeaderboard()
        {
            List<SeasonStanding> standings = State.Traders
                .Select(trader => new SeasonStanding
                {
                    TraderId = trader.Id,
                    TraderName = trader.Name,
                    Score = GetSeasonPoints(trader),
                })
                .OrderByDescending(standing => standing.Score)
                .ThenBy(standing => standing.TraderId, StringComparer.Ordinal)
                .ToList();
            for (int index = 0; index < standings.Count; index++)
            {
                standings[index].Rank = index + 1;
            }

            return standings;
        }

        /// <summary>Etkin haberlerin fiyatı götürdüğü yön: 1 etkisiz, 1.3 fiyat %30 yukarı çekiliyor.</summary>
        public decimal GetNewsFactor(string productId)
        {
            decimal factor = 1m;
            foreach (NewsItem news in State.News)
            {
                if (news.ProductId == productId && IsActive(news))
                {
                    factor += GetPriceDirection(news.Kind) * news.Impact;
                }
            }

            return Clamp(factor, Config.MinNewsFactor, Config.MaxNewsFactor);
        }

        private static int GetPriceDirection(NewsKind kind)
        {
            switch (kind)
            {
                case NewsKind.Scarcity:
                case NewsKind.DemandBoom:
                    return 1;
                case NewsKind.Glut:
                case NewsKind.DemandDrop:
                    return -1;
                default:
                    return 0;
            }
        }

        private static decimal Clamp(decimal value, decimal min, decimal max) => Math.Min(max, Math.Max(min, value));

        private bool IsActive(NewsItem news) =>
            State.Hour < news.StartHour + (news.DurationHours > 0 ? news.DurationHours : Config.NewsDurationHours);

        private bool HasActiveNews(string productId, NewsKind kind) =>
            State.News.Exists(news => news.ProductId == productId && news.Kind == kind && IsActive(news));

        private decimal GetTradableValue(string productId, int quantity)
        {
            ProductState product = GetProduct(productId);
            return product.Category == ProductCategory.Collectible ? 0m : product.CurrentPrice * quantity;
        }

        private ProductState GetProduct(string productId) =>
            FindProduct(productId) ?? throw new InvalidOperationException($"Kayıtta olmayan ürün: {productId}");

        private void AddMissingProducts()
        {
            foreach (ProductDefinition definition in Config.Products)
            {
                if (FindProduct(definition.Id) != null)
                {
                    continue;
                }

                State.Products.Add(new ProductState
                {
                    Id = definition.Id,
                    Name = definition.Name,
                    Category = definition.IsCollectible ? ProductCategory.Collectible : ProductCategory.Basic,
                    BasePrice = definition.BasePrice,
                    CurrentPrice = definition.BasePrice,
                    DailyCustomers = definition.DailyCustomersPerTrader,
                    DailyQuota = definition.DailyWholesaleQuota,
                    IconKey = definition.Id,
                    PriceHistory = new List<decimal> { definition.BasePrice },
                });
            }
        }

        /// <summary>Eski kayıtta ve yeni eklenen üründe eksik olan fiyatlar.</summary>
        private void FillMissingPrices()
        {
            foreach (ProductState product in State.Products)
            {
                if (product.ExactPrice <= 0m)
                {
                    product.ExactPrice = product.CurrentPrice;
                }

                if (product.Category == ProductCategory.Basic && product.WholesalePrice <= 0m)
                {
                    SetWholesalePrice(product);
                }
            }

            State.RandomState = random.State;
        }

        private string CreateId(string prefix) => $"{prefix}_{State.NextId++}";

        private void Emit(
            EconomyEventType type,
            string? traderId = null,
            string? productId = null,
            int quantity = 0,
            decimal amount = 0m,
            decimal profit = 0m,
            string? counterpartyId = null,
            string? subjectId = null)
        {
            pendingEvents.Add(new EconomyEvent(
                type, State.Hour, traderId, productId, quantity, amount, profit, counterpartyId, subjectId));
        }

        /// <summary>Sisteme giren (artı) veya sistemden çıkan (eksi) parayı bakiyeye ve deftere işler.</summary>
        private void MoveMoney(Trader trader, MoneyFlow flow, decimal amount)
        {
            trader.Balance += amount;
            State.MoneyFlows.TryGetValue(flow, out decimal total);
            State.MoneyFlows[flow] = total + amount;
        }

        private static int GetStock(Trader trader, string productId) =>
            trader.Inventory.TryGetValue(productId, out InventoryItem? item) ? item.Quantity : 0;

        private static void AddStock(Trader trader, string productId, int quantity, decimal unitCost)
        {
            if (!trader.Inventory.TryGetValue(productId, out InventoryItem? item))
            {
                item = new InventoryItem();
                trader.Inventory[productId] = item;
            }

            // Farklı fiyatlardan alınan mallar tek yığında durduğu için ağırlıklı ortalama tutulur.
            decimal totalCost = (item.AverageCost * item.Quantity) + (unitCost * quantity);
            item.Quantity += quantity;
            item.AverageCost = totalCost / item.Quantity;
        }

        /// <summary>Stoku düşer ve malın birim maliyetini döndürür.</summary>
        private static decimal RemoveStock(Trader trader, string productId, int quantity)
        {
            InventoryItem item = trader.Inventory[productId];
            item.Quantity -= quantity;
            if (item.Quantity == 0)
            {
                trader.Inventory.Remove(productId);
            }

            return item.AverageCost;
        }
    }
}

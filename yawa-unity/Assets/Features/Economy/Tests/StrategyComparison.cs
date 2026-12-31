#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy.Tests
{
    /// <summary>Aynı saatlerde oynayan, yalnızca kararları farklı üç oyuncu.</summary>
    public enum Strategy
    {
        /// <summary>Haberlere bakmaz: parasının yettiği en pahalı malı alır, piyasa fiyatına koyar.</summary>
        Rote,

        /// <summary>Haberlere ve toptancının fiyatına bakarak seçer.</summary>
        NewsFollower,

        /// <summary>Ezbere ticaret yapar, her gün varlığının bir kısmını kasabalılara verir.</summary>
        Donor,
    }

    public sealed class StrategyPlayer
    {
        private static readonly int[] visitHours = { 8, 12, 16, 19, 22 };

        private const decimal LEAST_GAIN = 0.05m;
        private const decimal GOOD_GAIN = 0.10m;

        private readonly Strategy strategy;
        private readonly EconomyEngine engine;

        public StrategyPlayer(Strategy strategy, EconomyEngine engine)
        {
            this.strategy = strategy;
            this.engine = engine;
        }

        private Trader Me => engine.FindTrader(SinglePlayerWorld.PLAYER_ID)!;

        public void PlayHour()
        {
            int hourOfDay = engine.State.Hour % engine.Config.HoursPerDay;
            if (!visitHours.Contains(hourOfDay))
            {
                return;
            }

            if (strategy == Strategy.Donor && hourOfDay == visitHours[0])
            {
                Donate(engine.GetSeasonScore(Me) * 0.1m);
            }

            RemoveStaleListings();
            BuyOrderGoods();
            Buy();
            CompleteOrders();
            Sell();
        }

        /// <summary>Ezbere oynayan ertesi gün, haberleri izleyen fiyat kaçınca hemen yeniden fiyatlar.</summary>
        private void RemoveStaleListings()
        {
            foreach (Listing listing in engine.State.Listings.Where(listing => listing.SellerId == Me.Id).ToList())
            {
                ProductState product = engine.FindProduct(listing.ProductId)!;
                bool isOld = engine.State.Hour - listing.CreatedAtHour >= engine.Config.HoursPerDay;
                bool isMispriced = listing.UnitPrice > product.CurrentPrice * 1.05m || listing.UnitPrice < product.CurrentPrice * 0.95m;
                if (isMispriced && (isOld || strategy == Strategy.NewsFollower))
                {
                    engine.CancelListing(Me.Id, listing.Id);
                }
            }
        }

        /// <summary>Üçü de siparişlere aynı özeni gösterir; fark yalnızca ticaret ve bağış kararında kalsın.</summary>
        private void BuyOrderGoods()
        {
            foreach (DailyOrder order in Me.Orders.Where(order => !order.IsCompleted))
            {
                int owned = Me.Inventory.TryGetValue(order.ProductId, out InventoryItem? item) ? item.Quantity : 0;
                if (owned < order.Quantity)
                {
                    engine.BuyFromWholesaler(Me.Id, order.ProductId, order.Quantity - owned);
                }
            }

            CompleteOrders();
        }

        private void CompleteOrders()
        {
            foreach (DailyOrder order in Me.Orders.Where(order => !order.IsCompleted).ToList())
            {
                engine.CompleteOrder(Me.Id, order.Id);
            }
        }

        private void Buy()
        {
            foreach (ProductState product in GetShoppingList().ToList())
            {
                int quantity = Math.Min(engine.GetRemainingQuota(Me, product), (int)(Me.Balance / engine.GetWholesalePrice(product)));
                engine.BuyFromWholesaler(Me.Id, product.Id, Math.Min(quantity, engine.GetRoomFor(Me, product.Id)));
            }
        }

        private IEnumerable<ProductState> GetShoppingList()
        {
            IEnumerable<ProductState> products = engine.State.Products.Where(product => product.Category == ProductCategory.Basic);
            if (strategy != Strategy.NewsFollower)
            {
                return products.OrderByDescending(product => product.CurrentPrice);
            }

            // Beklenen kâr: ucuz toptan fiyat ya da yükseleceği söylenen mal. Düşeceği söylenen malı almaz.
            return products
                .Where(product => GetExpectedGain(product) > LEAST_GAIN)
                .OrderByDescending(product => GetExpectedGain(product) >= GOOD_GAIN)
                .ThenByDescending(product => product.CurrentPrice);
        }

        private decimal GetExpectedGain(ProductState product) =>
            (GetExpectedPrice(product) / engine.GetWholesalePrice(product)) - 1m;

        private decimal GetExpectedPrice(ProductState product)
        {
            decimal target = product.BasePrice * engine.GetExpectedFactor(product.Id);
            return IsRising(product) ? Math.Max(target, product.CurrentPrice) : Math.Min(target * 1.05m, product.CurrentPrice);
        }

        private bool IsRising(ProductState product) => engine.GetExpectedFactor(product.Id) > 1.05m;

        private bool IsFalling(ProductState product) => engine.GetExpectedFactor(product.Id) < 0.95m;

        private void Sell()
        {
            foreach (string productId in Me.Inventory.Keys.OrderBy(id => id, StringComparer.Ordinal).ToList())
            {
                ProductState product = engine.FindProduct(productId)!;
                if (strategy == Strategy.NewsFollower && IsRising(product)
                    && product.CurrentPrice < product.BasePrice * engine.GetExpectedFactor(productId) * 0.94m)
                {
                    continue; // Fiyatın yükselmesini bekler.
                }

                bool isHurried = strategy == Strategy.NewsFollower && IsFalling(product);
                decimal price = isHurried ? Money.Round(product.CurrentPrice * 0.95m) : product.CurrentPrice;
                engine.CreateListing(Me.Id, productId, Me.Inventory[productId].Quantity, price);
            }
        }

        private void Donate(decimal budget)
        {
            foreach (DreamDefinition dream in engine.Config.Dreams.Where(dream => engine.IsDreamOpen(Me, dream.Id)).ToList())
            {
                foreach ((string productId, int wanted) in dream.Needs)
                {
                    ProductState product = engine.FindProduct(productId)!;
                    decimal unitPrice = engine.GetWholesalePrice(product);
                    int missing = wanted - engine.GetDreamGiven(Me, dream.Id, productId);
                    int owned = Me.Inventory.TryGetValue(productId, out InventoryItem? item) ? item.Quantity : 0;
                    int toBuy = Math.Min(missing - owned, Math.Min(engine.GetRemainingQuota(Me, product), (int)(Math.Min(budget, Me.Balance) / unitPrice)));
                    if (toBuy > 0 && engine.BuyFromWholesaler(Me.Id, productId, toBuy).IsSuccess)
                    {
                        budget -= toBuy * unitPrice;
                        owned += toBuy;
                    }

                    if (missing > 0 && owned > 0)
                    {
                        engine.ContributeToDream(Me.Id, dream.Id, productId, Math.Min(missing, owned));
                    }
                }
            }
        }
    }

    public sealed class StrategyResult
    {
        public decimal Wealth { get; set; }
        public decimal Points { get; set; }
        public int Rank { get; set; }
        public int DreamCount { get; set; }
        public decimal LowestWealth { get; set; } = decimal.MaxValue;

        public static StrategyResult Play(Strategy strategy, ulong seed, int days, EconomyConfig? config = null)
        {
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Oyuncu", seed, config);
            var player = new StrategyPlayer(strategy, world.Engine);
            var result = new StrategyResult();
            for (int hour = 0; hour < days * world.Engine.Config.HoursPerDay; hour++)
            {
                player.PlayHour();
                world.AdvanceHour();
                result.LowestWealth = Math.Min(result.LowestWealth, world.Engine.GetSeasonScore(world.Player));
            }

            world.Engine.DrainEvents();
            result.Wealth = world.Engine.GetSeasonScore(world.Player);
            result.Points = world.Engine.GetSeasonPoints(world.Player);
            result.Rank = world.Engine.GetLeaderboard().Single(standing => standing.TraderId == world.Player.Id).Rank;
            result.DreamCount = world.Player.Dreams.Count(dream => dream.IsCompleted);
            return result;
        }
    }
}

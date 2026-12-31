#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy.Tests
{
    /// <summary>Simülasyonda gerçek oyuncunun yerini tutan davranışlar.</summary>
    public enum PlayerKind
    {
        /// <summary>Hiç oynamaz.</summary>
        Idle,

        /// <summary>Günde iki kez girer, rastgele mal alıp rastgele fiyatla satar.</summary>
        Novice,

        /// <summary>Günde iki kez girer, makul ticaret yapar.</summary>
        Casual,

        /// <summary>Günde beş kez girer, haberlerin yarısını kullanır.</summary>
        Regular,

        /// <summary>Uyanık olduğu her saat girer, bütün haberleri kullanır ve marka kurar.</summary>
        Expert,
    }

    public sealed class SimulatedPlayer
    {
        private readonly PlayerKind kind;
        private readonly EconomyEngine engine;
        private readonly DeterministicRandom random;
        private readonly BotTrader trader;

        public SimulatedPlayer(PlayerKind kind, EconomyEngine engine, ulong seed)
        {
            this.kind = kind;
            this.engine = engine;
            random = new DeterministicRandom(seed);
            trader = new BotTrader(engine, CreatePersonality(kind), random);
        }

        public void PlayHour()
        {
            int hourOfDay = engine.State.Hour % engine.Config.HoursPerDay;
            if (!GetVisitHours(kind).Contains(hourOfDay))
            {
                return;
            }

            if (kind == PlayerKind.Novice)
            {
                PlayRandomly();
            }
            else
            {
                trader.Visit();
            }
        }

        private static IEnumerable<int> GetVisitHours(PlayerKind kind)
        {
            switch (kind)
            {
                case PlayerKind.Novice:
                case PlayerKind.Casual:
                    return new[] { 9, 20 };
                case PlayerKind.Regular:
                    return new[] { 8, 12, 16, 19, 22 };
                case PlayerKind.Expert:
                    return Enumerable.Range(7, 16);
                default:
                    return Array.Empty<int>();
            }
        }

        private static BotPersonality CreatePersonality(PlayerKind kind)
        {
            const string id = SinglePlayerWorld.PLAYER_ID;
            switch (kind)
            {
                case PlayerKind.Expert:
                    return new BotPersonality(id, "Oyuncu", 1m, 1.07m, 1m, 1m, 1m, 3, 1000m, "Kahve");
                case PlayerKind.Regular:
                    return new BotPersonality(id, "Oyuncu", 1m, 1.05m, 0.8m, 0.5m, 0.5m, 3, 1000m, "Kahve");
                default:
                    return new BotPersonality(id, "Oyuncu", 1m, 1.03m, 0.7m, 0.2m, 0.3m, 3, 1000m, "Kahve");
            }
        }

        private void PlayRandomly()
        {
            Trader player = engine.FindTrader(SinglePlayerWorld.PLAYER_ID)!;
            List<ProductState> affordable = engine.State.Products
                .Where(product => product.Category == ProductCategory.Basic)
                .Where(product => engine.GetWholesalePrice(product) <= player.Balance)
                .ToList();
            if (affordable.Count > 0)
            {
                ProductState picked = affordable[random.NextInt(affordable.Count)];
                int quantity = Math.Min(
                    engine.GetRemainingQuota(player, picked),
                    (int)(player.Balance * random.NextBetween(0.2m, 0.9m) / engine.GetWholesalePrice(picked)));
                engine.BuyFromWholesaler(player.Id, picked.Id, quantity);
            }

            foreach (string productId in player.Inventory.Keys.OrderBy(id => id, StringComparer.Ordinal).ToList())
            {
                decimal price = engine.FindProduct(productId)!.CurrentPrice * random.NextBetween(0.85m, 1.25m);
                engine.CreateListing(player.Id, productId, player.Inventory[productId].Quantity, Money.Round(price));
            }
        }
    }
}

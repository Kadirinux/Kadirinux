#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy.Tests
{
    /// <summary>Botlu pazarı bir oyuncu tipiyle sezonlarca oynatır ve denge ölçülerini toplar.</summary>
    public sealed class SeasonSimulation
    {
        // İlk gün herkes ilk malını alırken tezgâhın seyrek olması doğaldır, ölçüme katılmaz.
        private const int WARM_UP_HOURS = 24;

        public SinglePlayerWorld World { get; private set; } = null!;
        public List<SeasonReport> Seasons { get; } = new List<SeasonReport>();

        public static SeasonSimulation Run(PlayerKind kind, ulong seed, int seasonCount, EconomyConfig? config = null)
        {
            var simulation = new SeasonSimulation
            {
                World = SinglePlayerWorld.CreateNew("Oyuncu", seed, config),
            };
            EconomyEngine engine = simulation.World.Engine;
            var player = new SimulatedPlayer(kind, engine, seed + 1000);
            for (int season = 0; season < seasonCount; season++)
            {
                simulation.Seasons.Add(PlaySeason(simulation.World, engine, player));
            }

            return simulation;
        }

        private static SeasonReport PlaySeason(SinglePlayerWorld world, EconomyEngine engine, SimulatedPlayer player)
        {
            var report = new SeasonReport();
            int seasonNumber = engine.State.SeasonNumber;
            while (engine.State.SeasonNumber == seasonNumber)
            {
                player.PlayHour();
                Observe(world, engine, report);
                world.AdvanceHour();
                foreach (EconomyEvent item in engine.DrainEvents())
                {
                    report.Record(item, engine);
                }
            }

            SeasonResult result = engine.State.PastSeasons[engine.State.PastSeasons.Count - 1];
            SeasonStanding standing = result.Standings.Single(entry => entry.TraderId == SinglePlayerWorld.PLAYER_ID);
            report.PlayerScore = standing.Score;
            report.PlayerRank = standing.Rank;
            report.TopScore = result.Standings[0].Score;
            report.BottomScore = result.Standings[result.Standings.Count - 1].Score;
            return report;
        }

        private static void Observe(SinglePlayerWorld world, EconomyEngine engine, SeasonReport report)
        {
            int hour = engine.State.Hour;
            decimal score = engine.GetSeasonScore(world.Player);
            report.LowestPlayerScore = Math.Min(report.LowestPlayerScore, score);
            if (hour % engine.Config.HoursPerDay == 0)
            {
                report.DailyPlayerScores.Add(score);
            }

            foreach (ProductState product in engine.State.Products.Where(item => item.Category == ProductCategory.Basic))
            {
                decimal ratio = product.CurrentPrice / product.BasePrice;
                report.LowestPriceRatio = Math.Min(report.LowestPriceRatio, ratio);
                report.HighestPriceRatio = Math.Max(report.HighestPriceRatio, ratio);
                if (hour < WARM_UP_HOURS)
                {
                    continue;
                }

                report.ObservedHours.TryGetValue(product.Id, out int observed);
                report.ObservedHours[product.Id] = observed + 1;
                if (engine.State.Listings.Exists(listing => listing.ProductId == product.Id))
                {
                    report.StockedHours.TryGetValue(product.Id, out int stocked);
                    report.StockedHours[product.Id] = stocked + 1;
                }
            }

            if (hour >= WARM_UP_HOURS && engine.State.Listings.Count == 0)
            {
                report.EmptyMarketHours++;
            }
        }
    }

    public sealed class SeasonReport
    {
        public decimal PlayerScore { get; set; }
        public int PlayerRank { get; set; }
        public decimal TopScore { get; set; }
        public decimal BottomScore { get; set; }
        public decimal LowestPlayerScore { get; set; } = decimal.MaxValue;
        public decimal LowestPriceRatio { get; set; } = decimal.MaxValue;
        public decimal HighestPriceRatio { get; set; }
        public int EmptyMarketHours { get; set; }
        public int? FirstBrandDay { get; private set; }
        public int PlayerSales { get; private set; }
        public int PlayerLosingSales { get; private set; }
        public int PlayerCollectibles { get; private set; }
        public int BotSales { get; private set; }
        public int BotBrands { get; private set; }
        public int BotCollectibles { get; private set; }
        public List<decimal> DailyPlayerScores { get; } = new List<decimal>();
        public Dictionary<string, int> ObservedHours { get; } = new Dictionary<string, int>();
        public Dictionary<string, int> StockedHours { get; } = new Dictionary<string, int>();

        /// <summary>Ürünün en az bir ilanda bulunduğu saatlerin oranı.</summary>
        public decimal GetAvailability(string productId)
        {
            StockedHours.TryGetValue(productId, out int stocked);
            return (decimal)stocked / ObservedHours[productId];
        }

        public void Record(EconomyEvent item, EconomyEngine engine)
        {
            bool isPlayer = item.TraderId == SinglePlayerWorld.PLAYER_ID;
            switch (item.Type)
            {
                case EconomyEventType.ListingSold when isPlayer:
                    PlayerSales += item.Quantity;
                    PlayerLosingSales += item.Profit < 0m ? item.Quantity : 0;
                    break;
                case EconomyEventType.ListingSold:
                    BotSales += item.Quantity;
                    break;
                case EconomyEventType.BrandCreated when isPlayer:
                    FirstBrandDay ??= (item.Hour / engine.Config.HoursPerDay) + 1;
                    break;
                case EconomyEventType.BrandCreated:
                    BotBrands++;
                    break;
                case EconomyEventType.CollectibleBought when isPlayer:
                    PlayerCollectibles++;
                    break;
                case EconomyEventType.CollectibleBought:
                    BotCollectibles++;
                    break;
            }
        }
    }
}

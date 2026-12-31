#nullable enable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    /// <summary>
    /// Oyunun dengesini üç sezonluk bot simülasyonlarıyla korur. Sınırlar ölçülen değerlerden
    /// geniş tutuldu; bu testler ince ayarı değil, ekonominin bozulmasını yakalar.
    /// </summary>
    public sealed class SeasonBalanceTests
    {
        private const int SEED_COUNT = 6;
        private const int SEASON_COUNT = 3;

        private static readonly Dictionary<PlayerKind, List<SeasonSimulation>> cache =
            new Dictionary<PlayerKind, List<SeasonSimulation>>();

        [Test]
        public void should_keepEveryProductOnMarket_when_threeSeasonsPass([Values] PlayerKind kind)
        {
            foreach (SeasonReport season in GetSeasons(kind))
            {
                Assert.That(season.EmptyMarketHours, Is.LessThanOrEqualTo(12));
                foreach (string productId in season.ObservedHours.Keys)
                {
                    // Toptancının pahalı gününde rakipler o malı almaz; mal seyrekleşir ama kaybolmaz.
                    Assert.That(season.GetAvailability(productId), Is.GreaterThan(0.3m), productId);
                }
            }
        }

        [Test]
        public void should_neverGoBankrupt_when_playerIsUnskilled(
            [Values(PlayerKind.Idle, PlayerKind.Novice)] PlayerKind kind) =>
            Assert.That(GetSeasons(kind).Min(season => season.LowestPlayerScore), Is.GreaterThan(50m));

        [Test]
        public void should_rewardSkill_when_firstSeasonEnds()
        {
            decimal idle = GetMedianFirstScore(PlayerKind.Idle);
            decimal novice = GetMedianFirstScore(PlayerKind.Novice);
            decimal casual = GetMedianFirstScore(PlayerKind.Casual);
            decimal regular = GetMedianFirstScore(PlayerKind.Regular);

            Assert.That(novice, Is.GreaterThan(idle * 2m));
            Assert.That(casual, Is.GreaterThan(novice * 2m));
            Assert.That(regular, Is.GreaterThan(casual));
        }

        [Test]
        public void should_reachFirstBrandMidSeason_when_playerIsRegular()
        {
            foreach (SeasonSimulation run in GetRuns(PlayerKind.Regular))
            {
                Assert.That(run.Seasons[0].FirstBrandDay, Is.InRange(8, 24));
            }
        }

        [Test]
        public void should_keepPricesInsideLimits_when_threeSeasonsPass([Values] PlayerKind kind)
        {
            // Fiyat sınıra yapışmamalı: taslakta alt sınır 0,5, üst sınır 5 kattı.
            Assert.That(GetSeasons(kind).Min(season => season.LowestPriceRatio), Is.GreaterThan(0.5m));
            Assert.That(GetSeasons(kind).Max(season => season.HighestPriceRatio), Is.LessThan(3.5m));
        }

        [Test]
        public void should_accountForEveryYawa_when_threeSeasonsPass([Values] PlayerKind kind)
        {
            foreach (SeasonSimulation run in GetRuns(kind))
            {
                EconomyState state = run.World.Engine.State;
                Assert.That(state.Traders.Sum(trader => trader.Balance), Is.EqualTo(state.MoneyFlows.Values.Sum()));
                Assert.That(state.Traders.Min(trader => trader.Balance), Is.GreaterThanOrEqualTo(0m));
            }
        }

        [Test]
        public void should_repeatExactly_when_seedIsSame()
        {
            SeasonSimulation first = SeasonSimulation.Run(PlayerKind.Regular, 99UL, 1);
            SeasonSimulation second = SeasonSimulation.Run(PlayerKind.Regular, 99UL, 1);

            Assert.That(second.Seasons[0].DailyPlayerScores, Is.EqualTo(first.Seasons[0].DailyPlayerScores));
            Assert.That(second.World.Engine.State.RandomState, Is.EqualTo(first.World.Engine.State.RandomState));
        }

        private static decimal GetMedianFirstScore(PlayerKind kind) => GetRuns(kind)
            .Select(run => run.Seasons[0].PlayerScore)
            .OrderBy(score => score)
            .ElementAt(SEED_COUNT / 2);

        private static IEnumerable<SeasonReport> GetSeasons(PlayerKind kind) => GetRuns(kind).SelectMany(run => run.Seasons);

        private static List<SeasonSimulation> GetRuns(PlayerKind kind)
        {
            if (!cache.TryGetValue(kind, out List<SeasonSimulation>? runs))
            {
                runs = Enumerable.Range(1, SEED_COUNT)
                    .Select(seed => SeasonSimulation.Run(kind, (ulong)seed, SEASON_COUNT))
                    .ToList();
                cache[kind] = runs;
            }

            return runs;
        }
    }
}

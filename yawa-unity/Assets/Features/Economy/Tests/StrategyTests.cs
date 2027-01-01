#nullable enable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    /// <summary>
    /// Ticaretin gerçek bir karar olduğunu korur: haberleri izleyen, ezbere oynayanı açık farkla geçmeli;
    /// kasabayı kullanan, kullanmayanı geçmeli; ezbere oynayan da batmamalı.
    /// </summary>
    public sealed class StrategyTests
    {
        private const int SEED_COUNT = 24;
        private const int DAYS = 25;
        private const int TRADER_COUNT = 6;

        private static readonly Dictionary<Strategy, List<StrategyResult>> cache = new Dictionary<Strategy, List<StrategyResult>>();

        [Test]
        public void should_beatRotePlayClearly_when_newsIsFollowed()
        {
            Assert.That(GetMedian(Strategy.NewsFollower, result => result.Wealth), Is.GreaterThan(GetMedian(Strategy.Rote, result => result.Wealth) * 1.4m));
            Assert.That(GetMedian(Strategy.NewsFollower, result => result.Points), Is.GreaterThan(GetMedian(Strategy.Rote, result => result.Points) * 1.2m));

            // Aynı tohumlarda karşılaştırma: fark birkaç şanslı oyundan gelmesin.
            int wins = GetResults(Strategy.NewsFollower).Zip(GetResults(Strategy.Rote), (news, rote) => news.Wealth > rote.Wealth).Count(isWin => isWin);
            Assert.That(wins, Is.GreaterThanOrEqualTo(SEED_COUNT * 3 / 4));
        }

        [Test]
        public void should_earnClearlyMore_when_townIsUsed()
        {
            List<StrategyResult> townUsers = GetResults(Strategy.TownUser);

            // Aynı ticareti yapan iki oyuncudan kasabayı kullanan açıkça öne geçmeli, yoksa açmanın anlamı kalmaz.
            // Bu bot her işi her gün kusursuz yaptırır, gerçek oyuncu daha az kazanır; üst sınır bu yüzden geniş.
            decimal without = GetMedian(Strategy.Bargainer, result => result.Wealth);
            Assert.That(GetMedian(Strategy.TownUser, result => result.Wealth), Is.InRange(without * 1.25m, without * 2.6m));
            Assert.That(townUsers.Average(result => result.DreamCount), Is.GreaterThan(5d));
        }

        [Test]
        public void should_growSlowlyButSafely_when_playingByRote()
        {
            Assert.That(GetResults(Strategy.Rote).Min(result => result.LowestWealth), Is.GreaterThan(1000m), "başlangıç parasının altına düşmez");
            Assert.That(GetResults(Strategy.Rote).Min(result => result.Wealth), Is.GreaterThan(15000m));
        }

        [Test]
        public void should_printComparisonTable()
        {
            TestContext.Progress.WriteLine("| Oyuncu | Varlık (ortanca) | En az | En çok | Puan (ortanca) | Ortalama sıra | Birincilik | Sonunculuk | En düşük an | Açılan bina |");
            TestContext.Progress.WriteLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (Strategy strategy in new[] { Strategy.Rote, Strategy.NewsFollower, Strategy.Bargainer, Strategy.TownUser })
            {
                List<StrategyResult> results = GetResults(strategy);
                TestContext.Progress.WriteLine(
                    $"| {strategy} | {GetMedian(strategy, result => result.Wealth)} | {results.Min(result => result.Wealth)} | {results.Max(result => result.Wealth)} "
                    + $"| {GetMedian(strategy, result => result.Points)} | {results.Average(result => result.Rank):0.0} "
                    + $"| {results.Count(result => result.Rank == 1)}/{SEED_COUNT} | {results.Count(result => result.Rank == TRADER_COUNT)}/{SEED_COUNT} "
                    + $"| {results.Min(result => result.LowestWealth)} | {results.Average(result => result.DreamCount):0.0} |");
            }

            Assert.Pass();
        }

        private static decimal GetMedian(Strategy strategy, System.Func<StrategyResult, decimal> select) =>
            GetResults(strategy).Select(select).OrderBy(value => value).ElementAt(SEED_COUNT / 2);

        private static List<StrategyResult> GetResults(Strategy strategy)
        {
            if (!cache.TryGetValue(strategy, out List<StrategyResult>? results))
            {
                results = Enumerable.Range(1, SEED_COUNT).Select(seed => StrategyResult.Play(strategy, (ulong)seed, DAYS)).ToList();
                cache[strategy] = results;
            }

            return results;
        }
    }
}

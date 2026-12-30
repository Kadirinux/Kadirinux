#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    /// <summary>Kasabalıların hayalleri: kurallar ve ne kadar sürede bittikleri.</summary>
    public sealed class DreamTests
    {
        private const string PLAYER = "player";
        private const string FIRST = "firin";
        private const string SECOND = "manav";
        private const string THIRD = "santral";

        private EconomyEngine engine = null!;

        private Trader Player => engine.FindTrader(PLAYER)!;

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 42UL);
            engine.AddTrader(PLAYER, "Oyuncu");
            engine.DrainEvents();
        }

        [Test]
        public void should_openTwoDreams_when_gameStarts()
        {
            Assert.That(engine.Config.Dreams.Select(dream => engine.IsDreamOpen(Player, dream.Id)).Count(isOpen => isOpen), Is.EqualTo(2));
            AssertError(engine.ContributeToDream(PLAYER, THIRD, ProductIds.APPLE, 1), EconomyError.DreamNotOpen);
            AssertError(engine.ContributeToDream(PLAYER, "yok", ProductIds.APPLE, 1), EconomyError.DreamNotOpen);
        }

        [Test]
        public void should_takeGoodsButNoMoney_when_contributing()
        {
            decimal balance = Player.Balance;

            Assert.That(engine.ContributeToDream(PLAYER, FIRST, ProductIds.BREAD, 5).IsSuccess, Is.True);

            Assert.That(Player.Inventory.ContainsKey(ProductIds.BREAD), Is.False);
            Assert.That(engine.GetDreamGiven(Player, FIRST, ProductIds.BREAD), Is.EqualTo(5));
            Assert.That(Player.Balance, Is.EqualTo(balance));
        }

        [TestCase(0, EconomyError.InvalidQuantity)]
        [TestCase(-3, EconomyError.InvalidQuantity)]
        [TestCase(11, EconomyError.InvalidQuantity)]
        [TestCase(9, EconomyError.NotEnoughStock)]
        public void should_rejectContribution_when_quantityIsWrong(int quantity, EconomyError expected) =>
            AssertError(engine.ContributeToDream(PLAYER, FIRST, ProductIds.BREAD, quantity), expected);

        [Test]
        public void should_rejectContribution_when_dreamDoesNotNeedTheProduct() =>
            AssertError(engine.ContributeToDream(PLAYER, FIRST, ProductIds.CAR, 1), EconomyError.DreamDoesNotNeed);

        [Test]
        public void should_openNextAndRaiseQuota_when_dreamCompletes()
        {
            ProductState bread = engine.FindProduct(ProductIds.BREAD)!;
            int quotaBefore = engine.GetRemainingQuota(Player, bread);

            Complete(FIRST);

            Assert.That(engine.IsDreamCompleted(Player, FIRST), Is.True);
            Assert.That(engine.IsDreamOpen(Player, FIRST), Is.False);
            Assert.That(engine.IsDreamOpen(Player, THIRD), Is.True);
            Assert.That(engine.GetRemainingQuota(Player, bread), Is.EqualTo(quotaBefore + engine.GetDreamQuotaBonus(bread)));
            Assert.That(engine.DrainEvents().Count(item => item.Type == EconomyEventType.DreamCompleted && item.SubjectId == FIRST), Is.EqualTo(1));
            AssertError(engine.ContributeToDream(PLAYER, FIRST, ProductIds.BREAD, 1), EconomyError.DreamNotOpen);
        }

        [Test]
        public void should_keepDreams_when_seasonEnds()
        {
            Complete(FIRST);
            Player.Inventory[ProductIds.APPLE] = new InventoryItem { Quantity = 3, AverageCost = 1m };
            engine.ContributeToDream(PLAYER, SECOND, ProductIds.APPLE, 3);
            while (engine.State.SeasonNumber == 1)
            {
                engine.AdvanceHour();
            }

            Assert.That(engine.IsDreamCompleted(Player, FIRST), Is.True);
            Assert.That(engine.GetDreamGiven(Player, SECOND, ProductIds.APPLE), Is.EqualTo(3));
        }

        [Test]
        public void should_useKnownProducts_when_dreamsAreDefined()
        {
            foreach (DreamDefinition dream in engine.Config.Dreams)
            {
                Assert.That(dream.Needs, Is.Not.Empty, dream.Id);
                Assert.That(dream.Needs.All(need => need.Quantity > 0 && engine.FindProduct(need.ProductId)?.Category == ProductCategory.Basic), Is.True, dream.Id);
            }

            Assert.That(engine.Config.Dreams.Select(dream => dream.Id).Distinct().Count(), Is.EqualTo(engine.Config.Dreams.Count));
        }

        [Test]
        public void should_paceDreamsAcrossSeasons_when_playerGivesPartOfTheEarnings()
        {
            List<double> firstDays = new List<double>(), lastDays = new List<double>();
            for (ulong seed = 1; seed <= 6; seed++)
            {
                List<double> days = MeasureCompletionDays(PlayerKind.Regular, seed);
                TestContext.WriteLine(string.Join("  ", days.Select(day => day.ToString("0.0"))));
                Assert.That(days, Has.Count.EqualTo(engine.Config.Dreams.Count), $"tohum {seed}");
                firstDays.Add(days[0]);
                lastDays.Add(days.Last());
            }

            // İlk hayal ilk günlerde, sonuncusu bir sezonun ortasından sonra bitmeli.
            Assert.That(firstDays.Max(), Is.LessThan(3));
            Assert.That(lastDays.Min(), Is.GreaterThan(15));
        }

        private static List<double> MeasureCompletionDays(PlayerKind kind, ulong seed)
        {
            const int MAX_SEASONS = 3;
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Oyuncu", seed);
            EconomyEngine market = world.Engine;
            var player = new SimulatedPlayer(kind, market, seed + 1000);
            var days = new List<double>();
            int totalHours = market.Config.SeasonHours * MAX_SEASONS;
            for (int hour = 0; hour < totalHours && days.Count < market.Config.Dreams.Count; hour++)
            {
                if (hour % 4 == 0)
                {
                    GivePart(world);
                }

                player.PlayHour();
                world.AdvanceHour();
                days.AddRange(market.DrainEvents().Where(item => item.Type == EconomyEventType.DreamCompleted).Select(_ => hour / (double)market.Config.HoursPerDay));
            }

            return days;
        }

        // Kasasının dörtte birini geçmeyen malı alıp hemen verir; kalanıyla ticareti sürdürür.
        private static void GivePart(SinglePlayerWorld world)
        {
            const decimal SHARE = 0.25m;
            EconomyEngine market = world.Engine;
            foreach (DreamDefinition dream in market.Config.Dreams.Where(dream => market.IsDreamOpen(world.Player, dream.Id)).ToList())
            {
                foreach ((string productId, int needed) in dream.Needs)
                {
                    ProductState product = market.FindProduct(productId)!;
                    int missing = needed - market.GetDreamGiven(world.Player, dream.Id, productId);
                    int affordable = (int)(world.Player.Balance * SHARE / market.GetWholesalePrice(product));
                    int quantity = Math.Min(missing, Math.Min(affordable, market.GetRemainingQuota(world.Player, product)));
                    if (quantity > 0 && market.BuyFromWholesaler(SinglePlayerWorld.PLAYER_ID, productId, quantity).IsSuccess)
                    {
                        market.ContributeToDream(SinglePlayerWorld.PLAYER_ID, dream.Id, productId, quantity);
                    }
                }
            }
        }

        private static void AssertError(CommandResult result, EconomyError expected) => Assert.That(result.Error, Is.EqualTo(expected));

        private void Complete(string dreamId)
        {
            foreach ((string productId, int quantity) in engine.Config.Dreams.Single(dream => dream.Id == dreamId).Needs)
            {
                Player.Inventory[productId] = new InventoryItem { Quantity = quantity, AverageCost = 1m };
                Assert.That(engine.ContributeToDream(PLAYER, dreamId, productId, quantity).IsSuccess, Is.True);
            }
        }
    }
}

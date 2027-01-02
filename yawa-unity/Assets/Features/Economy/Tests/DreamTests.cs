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
        private const string CHAPTER = "firin_kurabiye";
        private const string RIVAL = "rival";

        private EconomyEngine engine = null!;

        private Trader Player => engine.FindTrader(PLAYER)!;

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 42UL);
            engine.AddTrader(PLAYER, "Oyuncu");
            engine.AddTrader(RIVAL, "Rakip");
            engine.FindTrader(RIVAL)!.Balance = 100000m;
            engine.DrainEvents();
        }

        [Test]
        public void should_openTwoDreams_when_gameStarts() =>
            Assert.That(engine.Config.Dreams.Where(dream => engine.IsDreamOpen(Player, dream.Id)).Select(dream => dream.Id), Is.EqualTo(new[] { FIRST, SECOND }));

        [Test]
        public void should_openTheBakery_when_threeBreadsAreSold()
        {
            SellToRival(ProductIds.BREAD, 2, 10m);
            Assert.That(DoneOf(FIRST), Is.EqualTo(2m), "zararına satış da satıştır");
            Assert.That(engine.IsDreamCompleted(Player, FIRST), Is.False);

            SellToRival(ProductIds.BREAD, 1, 20m);

            Assert.That(engine.IsDreamCompleted(Player, FIRST), Is.True);
            Assert.That(engine.IsDreamOpen(Player, THIRD), Is.True);
            Assert.That(engine.DrainEvents().Count(item => item.Type == EconomyEventType.DreamCompleted && item.SubjectId == FIRST), Is.EqualTo(1));
        }

        [Test]
        public void should_countOnlyProfit_when_dreamAsksForEarnings()
        {
            Player.Inventory[ProductIds.APPLE] = new InventoryItem { Quantity = 5, AverageCost = 60m };
            SellToRival(ProductIds.APPLE, 1, 40m);
            Assert.That(DoneOf(SECOND), Is.Zero);

            SellToRival(ProductIds.APPLE, 2, 100m);

            Assert.That(DoneOf(SECOND), Is.InRange(70m, 80m));
        }

        [Test]
        public void should_ignoreTrades_when_dreamIsNotOpenYet()
        {
            Player.Inventory[ProductIds.PHONE] = new InventoryItem { Quantity = 2, AverageCost = 500m };
            SellToRival(ProductIds.PHONE, 2, 900m);

            Assert.That(DoneOf(THIRD), Is.Zero);
        }

        [Test]
        public void should_countOrdersAndDealsFromBothSides_when_dreamsAskForThem()
        {
            foreach (string id in new[] { FIRST, SECOND, THIRD })
            {
                Player.Dreams.Add(new DreamProgress { DreamId = id, IsCompleted = true });
            }

            Player.Orders.Add(new DailyOrder { Id = "test", ProductId = ProductIds.APPLE, Quantity = 1, Reward = 120m });
            engine.CompleteOrder(PLAYER, "test");
            Assert.That(DoneOf("okul"), Is.EqualTo(1m));

            string mine = engine.CreateListing(PLAYER, ProductIds.BREAD, 1, 20m).CreatedId!, theirs = engine.CreateListing(RIVAL, ProductIds.BREAD, 1, 20m).CreatedId!;
            engine.AcceptOffer(PLAYER, engine.MakeOffer(RIVAL, mine, 1, 15m).CreatedId!);
            engine.AcceptOffer(RIVAL, engine.MakeOffer(PLAYER, theirs, 1, 15m).CreatedId!);
            Assert.That(DoneOf("belediye"), Is.EqualTo(2m));
        }

        [Test]
        public void should_notOpenPlaces_when_traderIsABot()
        {
            engine.FindTrader(RIVAL)!.HasTown = false;
            string listing = engine.CreateListing(RIVAL, ProductIds.BREAD, 5, 20m).CreatedId!;
            engine.BuyListing(PLAYER, listing, 5);

            Assert.That(engine.FindTrader(RIVAL)!.Dreams, Is.Empty);
            Assert.That(SinglePlayerWorld.CreateNew("Oyuncu", 1UL).Engine.State.Traders.Count(trader => trader.HasTown), Is.EqualTo(1));
        }

        [Test]
        public void should_keepProgress_when_seasonEnds()
        {
            SellToRival(ProductIds.BREAD, 2, 20m);
            while (engine.State.SeasonNumber == 1)
            {
                engine.AdvanceHour();
            }

            Assert.That(DoneOf(FIRST), Is.EqualTo(2m));
        }

        [Test]
        public void should_returnGoods_when_oldSaveHasHalfADonation()
        {
            Player.Dreams.Add(new DreamProgress { DreamId = SECOND, Given = { [ProductIds.APPLE] = 7, ["silinmis_mal"] = 2 } });
            Player.Dreams.Add(new DreamProgress { DreamId = FIRST, IsCompleted = true, Given = { [ProductIds.BREAD] = 10 } });
            Player.Dreams.Add(new DreamProgress { DreamId = "firin_kurabiye", Given = { [ProductIds.APPLE] = 3 } });

            Assert.That(engine.ReturnOldDonations(PLAYER), Is.EqualTo(7));
            Assert.That(engine.ReturnOldDonations(PLAYER), Is.Zero);

            Assert.That(Player.Inventory[ProductIds.APPLE].Quantity, Is.EqualTo(12));
            Assert.That(engine.GetDreamGiven(Player, "firin_kurabiye", ProductIds.APPLE), Is.EqualTo(3), "devam dileğine verilen hediye kalır");
        }

        [Test]
        public void should_giveChaptersGoods_when_contributing()
        {
            Player.Dreams.Add(new DreamProgress { DreamId = FIRST, IsCompleted = true });
            decimal balance = Player.Balance;

            Assert.That(engine.ContributeToDream(PLAYER, CHAPTER, ProductIds.BREAD, 5).IsSuccess, Is.True);

            Assert.That(engine.GetDreamGiven(Player, CHAPTER, ProductIds.BREAD), Is.EqualTo(5));
            Assert.That(Player.Balance, Is.EqualTo(balance));
            AssertError(engine.ContributeToDream(PLAYER, FIRST, ProductIds.APPLE, 1), EconomyError.DreamNotOpen);
            AssertError(engine.ContributeToDream(PLAYER, CHAPTER, ProductIds.CAR, 1), EconomyError.DreamDoesNotNeed);
        }

        [TestCase(0, EconomyError.InvalidQuantity)]
        [TestCase(-3, EconomyError.InvalidQuantity)]
        [TestCase(9, EconomyError.InvalidQuantity)]
        [TestCase(6, EconomyError.NotEnoughStock)]
        public void should_rejectContribution_when_quantityIsWrong(int quantity, EconomyError expected)
        {
            Player.Dreams.Add(new DreamProgress { DreamId = FIRST, IsCompleted = true });
            AssertError(engine.ContributeToDream(PLAYER, CHAPTER, ProductIds.APPLE, quantity), expected);
        }

        [Test]
        public void should_useKnownProducts_when_dreamsAreDefined()
        {
            foreach (DreamDefinition dream in engine.Config.Dreams)
            {
                Assert.That(dream.Needs, Is.Empty, "yerler mal bağışıyla açılmaz");
                Assert.That(dream.Deeds, Is.Not.Empty, dream.Id);
                Assert.That(dream.Deeds.Select(deed => deed.Key), Is.Unique, dream.Id);
                Assert.That(dream.Deeds.All(deed => deed.Target > 0 && (deed.ProductId.Length == 0 || engine.FindProduct(deed.ProductId)?.Category == ProductCategory.Basic)), Is.True, dream.Id);
            }

            Assert.That(engine.Config.Chapters.All(chapter => chapter.Needs.Count > 0 && chapter.Deeds.Count == 0), Is.True);
        }

        [Test]
        public void should_paceDreamsAcrossTheSeason_when_playerJustTrades()
        {
            List<double> firstDays = new List<double>(), lastDays = new List<double>();
            for (ulong seed = 1; seed <= 12; seed++)
            {
                List<double> days = MeasureCompletionDays(seed);
                TestContext.Progress.WriteLine($"{seed}: " + string.Join("  ", days.Select(day => day.ToString("0.0"))));
                Assert.That(days, Has.Count.EqualTo(engine.Config.Dreams.Count), $"tohum {seed}");
                firstDays.Add(days[0]);
                lastDays.Add(days.Last());
            }

            // İlk yer ilk gün, sonuncusu sezonun ilk haftasından sonra ama sezon bitmeden açılmalı.
            Assert.That(firstDays.Max(), Is.LessThan(1.5));
            Assert.That(lastDays.Min(), Is.GreaterThan(7));
            Assert.That(lastDays.OrderBy(day => day).ElementAt(lastDays.Count / 2), Is.LessThan(30));
        }

        private static List<double> MeasureCompletionDays(ulong seed)
        {
            const int MAX_SEASONS = 3;
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Oyuncu", seed);
            EconomyEngine market = world.Engine;
            var player = new StrategyPlayer(Strategy.TownUser, market);
            var days = new List<double>();
            for (int hour = 0; hour < market.Config.SeasonHours * MAX_SEASONS && days.Count < market.Config.Dreams.Count; hour++)
            {
                player.PlayHour();
                world.AdvanceHour();
                days.AddRange(market.DrainEvents().Where(item => item.Type == EconomyEventType.DreamCompleted).Select(_ => hour / (double)market.Config.HoursPerDay));
            }

            return days;
        }

        private decimal DoneOf(string dreamId)
        {
            DreamDefinition dream = engine.Config.Dreams.Single(candidate => candidate.Id == dreamId);
            return engine.GetDeedDone(Player, dreamId, dream.Deeds[0]);
        }

        private void SellToRival(string productId, int quantity, decimal price)
        {
            CommandResult listed = engine.CreateListing(PLAYER, productId, quantity, price);
            Assert.That(listed.IsSuccess, Is.True, listed.Error.ToString());
            Assert.That(engine.BuyListing(RIVAL, listed.CreatedId!, quantity).IsSuccess, Is.True);
        }

        private static void AssertError(CommandResult result, EconomyError expected) => Assert.That(result.Error, Is.EqualTo(expected));
    }
}

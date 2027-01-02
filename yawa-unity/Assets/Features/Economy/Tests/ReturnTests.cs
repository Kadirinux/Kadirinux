#nullable enable
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    /// <summary>Geri dönme sebepleri: yokken satış, devam dilekleri ve sezon özeti.</summary>
    public sealed class ReturnTests
    {
        private const string PLAYER = "player";

        private EconomyEngine engine = null!;

        private Trader Player => engine.FindTrader(PLAYER)!;

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 42UL);
            engine.AddTrader(PLAYER, "Oyuncu");
            Player.Balance = 1000000m;
        }

        // ---------------------------------------------------------------- yokken satış

        [Test]
        public void should_sellAtMostOneDayOfCustomers_when_awayForLong()
        {
            Stock(ProductIds.BREAD, 45);
            engine.CreateListing(PLAYER, ProductIds.BREAD, 45, 18m);

            engine.SellWhileAway(PLAYER, 1m);

            int sold = 45 - engine.State.Listings.Single().Quantity;
            int customers = (int)engine.FindProduct(ProductIds.BREAD)!.DailyCustomers;
            Assert.That(sold, Is.InRange(1, customers));
        }

        [Test]
        public void should_notSellTwice_when_clockIsMovedAgainOnTheSameDay()
        {
            Stock(ProductIds.BREAD, 45);
            engine.CreateListing(PLAYER, ProductIds.BREAD, 45, 18m);
            engine.SellWhileAway(PLAYER, 1m);
            decimal balance = Player.Balance;

            engine.SellWhileAway(PLAYER, 1m);
            engine.SellWhileAway(PLAYER, 5m);

            Assert.That(Player.Balance, Is.EqualTo(balance));
        }

        [Test]
        public void should_changeNothingElse_when_away()
        {
            engine.CreateListing(PLAYER, ProductIds.APPLE, 5, 95m);
            int hour = engine.State.Hour;
            decimal price = engine.FindProduct(ProductIds.APPLE)!.CurrentPrice, demand = engine.FindProduct(ProductIds.APPLE)!.RecentDemand;
            decimal balance = Player.Balance;

            engine.SellWhileAway(PLAYER, 1m);

            Assert.That(engine.State.Hour, Is.EqualTo(hour));
            Assert.That(engine.FindProduct(ProductIds.APPLE)!.CurrentPrice, Is.EqualTo(price));
            Assert.That(engine.FindProduct(ProductIds.APPLE)!.RecentDemand, Is.EqualTo(demand));
            Assert.That(Player.Balance, Is.GreaterThanOrEqualTo(balance), "yokluk ceza olmaz");
        }

        [Test]
        public void should_sellNothing_when_priceIsAbsurdOrStallIsEmpty()
        {
            engine.SellWhileAway(PLAYER, 1m);
            Assert.That(Player.AwayShareUsedToday, Is.EqualTo(1m));
            engine.AdvanceDay();
            Assert.That(Player.AwayShareUsedToday, Is.EqualTo(0m));

            Stock(ProductIds.APPLE, 5);
            engine.CreateListing(PLAYER, ProductIds.APPLE, 5, engine.FindProduct(ProductIds.APPLE)!.CurrentPrice * 2m);
            engine.SellWhileAway(PLAYER, 1m);
            Assert.That(engine.State.Listings.Single().Quantity, Is.EqualTo(5));
        }

        // ---------------------------------------------------------------- devam dilekleri

        [Test]
        public void should_openChapterNextDay_when_placeOpens()
        {
            Complete("firin");
            engine.DrainEvents();
            Assert.That(engine.IsDreamOpen(Player, "firin_kurabiye"), Is.False);

            engine.AdvanceDay();

            Assert.That(engine.IsDreamOpen(Player, "firin_kurabiye"), Is.True);
            Assert.That(engine.DrainEvents().Count(item => item.Type == EconomyEventType.ChapterOpened && item.SubjectId == "firin_kurabiye"), Is.EqualTo(1));
            engine.AdvanceDay();
            Assert.That(engine.DrainEvents().Any(item => item.Type == EconomyEventType.ChapterOpened), Is.False, "bir kez haber verilir");
        }

        [Test]
        public void should_openChapter_when_placeWasOpenedInAnOldSave()
        {
            Player.Dreams.Add(new DreamProgress { DreamId = "firin", IsCompleted = true });

            Assert.That(engine.IsDreamOpen(Player, "firin_kurabiye"), Is.True);
        }

        [Test]
        public void should_waitForTheGarage_when_theSonIsAway()
        {
            foreach (string id in new[] { "firin", "santral", "firin_kurabiye", "firin_telefon" })
            {
                Player.Dreams.Add(new DreamProgress { DreamId = id, IsCompleted = true });
            }

            Assert.That(engine.IsDreamOpen(Player, "firin_yusuf"), Is.False);
            Player.Dreams.Add(new DreamProgress { DreamId = "garaj", IsCompleted = true });
            Assert.That(engine.IsDreamOpen(Player, "firin_yusuf"), Is.True);
        }

        [Test]
        public void should_givePointsButNoStorage_when_chapterCompletes()
        {
            Player.Dreams.Add(new DreamProgress { DreamId = "firin", IsCompleted = true });
            int room = engine.GetStorageCapacity(Player);
            decimal expected = engine.GetDreamPoints(engine.Config.Chapters.Single(chapter => chapter.Id == "firin_kurabiye"));
            engine.DrainEvents();

            Complete("firin_kurabiye");

            Assert.That(engine.GetStorageCapacity(Player), Is.EqualTo(room));
            Assert.That(engine.GetDonationPoints(Player), Is.EqualTo(expected));
            Assert.That(engine.DrainEvents().Count(item => item.Type == EconomyEventType.ChapterCompleted), Is.EqualTo(1));
        }

        [Test]
        public void should_chainOnlyKnownDreams_when_configIsRead()
        {
            string[] known = engine.Config.Dreams.Concat(engine.Config.Chapters).Select(dream => dream.Id).ToArray();

            Assert.That(known, Is.Unique);
            foreach (DreamDefinition chapter in engine.Config.Chapters)
            {
                Assert.That(chapter.AfterIds, Is.Not.Empty.And.SubsetOf(known), chapter.Id);
                Assert.That(chapter.AfterIds, Does.Not.Contain(chapter.Id));
            }
        }

        // ---------------------------------------------------------------- sezon özeti

        [Test]
        public void should_rememberTheSeason_when_itEnds()
        {
            Stock(ProductIds.APPLE, 10, 60m);
            engine.CreateListing(PLAYER, ProductIds.APPLE, 10, 90m);
            Complete("firin");
            engine.State.Hour = engine.Config.SeasonHours - 1;
            Stock(ProductIds.BREAD, 7);
            engine.SellWhileAway(PLAYER, 1m);
            decimal bestProfit = Player.BestSaleThisSeason!.Profit;

            engine.AdvanceHour();

            SeasonRecap recap = engine.State.PastSeasons.Single().Recaps.Single(item => item.TraderId == PLAYER);
            Assert.That(recap.BestSale!.ProductId, Is.EqualTo(ProductIds.APPLE));
            Assert.That(recap.BestSale.Profit, Is.GreaterThanOrEqualTo(bestProfit).And.GreaterThan(0m));
            Assert.That(recap.GoodsGiven, Is.Zero);
            Assert.That(recap.CompletedDreamIds, Is.EqualTo(new[] { "firin", "manav" }), "elmanın kârı manavı da açar");
            Assert.That(recap.ResetBalance, Is.GreaterThan(0m));
            Assert.That(recap.ResetGoods, Is.GreaterThanOrEqualTo(7));
            Assert.That(Player.BestSaleThisSeason, Is.Null);
            Assert.That(Player.GoodsGivenThisSeason, Is.Zero);
            Assert.That(engine.IsDreamOpen(Player, "firin_kurabiye"), Is.True, "devam dileği yeni sezonun ilk günü açılır");
        }

        private void Stock(string productId, int quantity, decimal cost = 18m) =>
            Player.Inventory[productId] = new InventoryItem { Quantity = quantity, AverageCost = cost };

        private void Complete(string dreamId)
        {
            if (dreamId == "firin")
            {
                // Üç ekmek satılınca açılır.
                engine.AddTrader("komsu", "Komşu");
                Stock(ProductIds.BREAD, 3);
                string listing = engine.CreateListing(PLAYER, ProductIds.BREAD, 3, 20m).CreatedId!;
                Assert.That(engine.BuyListing("komsu", listing, 3).IsSuccess, Is.True);
                return;
            }

            foreach ((string productId, int quantity) in engine.Config.Chapters.Single(chapter => chapter.Id == dreamId).Needs)
            {
                Stock(productId, quantity);
                Assert.That(engine.ContributeToDream(PLAYER, dreamId, productId, quantity).IsSuccess, Is.True);
            }
        }
    }

    internal static class EngineClock
    {
        public static void AdvanceDay(this EconomyEngine engine)
        {
            for (int hour = 0; hour < engine.Config.HoursPerDay; hour++)
            {
                engine.AdvanceHour();
            }
        }
    }
}

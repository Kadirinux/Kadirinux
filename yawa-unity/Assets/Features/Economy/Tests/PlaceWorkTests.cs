#nullable enable
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    /// <summary>Açılan yerlerin oyuncu için yaptığı işler.</summary>
    public sealed class PlaceWorkTests
    {
        private const string PLAYER = "player";
        private const string RIVAL = "rival";

        private EconomyEngine engine = null!;

        private Trader Player => engine.FindTrader(PLAYER)!;

        private Trader Rival => engine.FindTrader(RIVAL)!;

        private ProductState Apple => engine.FindProduct(ProductIds.APPLE)!;

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 42UL);
            engine.AddTrader(PLAYER, "Oyuncu");
            engine.AddTrader(RIVAL, "Rakip");
            engine.DrainEvents();
        }

        [Test]
        public void should_giveEachPlaceItsOwnWork_when_configured()
        {
            Assert.That(engine.Config.Dreams.Select(dream => dream.Work), Is.Unique.And.No.Member(PlaceWork.None));
            Assert.That(engine.Config.Chapters.All(chapter => chapter.Work == PlaceWork.None), Is.True);
        }

        [Test]
        public void should_refuse_when_placeIsClosedOrUnknown()
        {
            Assert.That(engine.UsePlace(PLAYER, "firin").Error, Is.EqualTo(EconomyError.PlaceClosed));
            Assert.That(engine.UsePlace(PLAYER, "yok").Error, Is.EqualTo(EconomyError.PlaceClosed));
        }

        [Test]
        public void should_bakeOnceADay_when_bakeryIsOpen()
        {
            Open("firin");

            Assert.That(engine.UsePlace(PLAYER, "firin").Amount, Is.EqualTo(8m));
            Assert.That(engine.UsePlace(PLAYER, "firin").Error, Is.EqualTo(EconomyError.PlaceUsedToday));
            Assert.That(Player.Inventory[ProductIds.BREAD].Quantity, Is.EqualTo(13));
            Assert.That(Player.Inventory[ProductIds.BREAD].AverageCost, Is.LessThan(engine.FindProduct(ProductIds.BREAD)!.CurrentPrice + 1m));

            engine.AdvanceDay();
            Assert.That(engine.UsePlace(PLAYER, "firin").IsSuccess, Is.True);
        }

        [Test]
        public void should_workTwiceADay_when_squareIsOpen()
        {
            Open("firin");
            Open("meydan");

            Assert.That(engine.UsePlace(PLAYER, "firin").IsSuccess, Is.True);
            Assert.That(engine.UsePlace(PLAYER, "firin").IsSuccess, Is.True);
            Assert.That(engine.UsePlace(PLAYER, "firin").Error, Is.EqualTo(EconomyError.PlaceUsedToday));
            Assert.That(engine.UsePlace(PLAYER, "meydan").IsSuccess, Is.False);
        }

        [Test]
        public void should_keepTheTurn_when_storageIsFull()
        {
            Open("firin");
            Stock(ProductIds.APPLE, engine.GetStorageCapacity(Player));

            Assert.That(engine.UsePlace(PLAYER, "firin").Error, Is.EqualTo(EconomyError.StorageFull));
            Stock(ProductIds.APPLE, 1);
            Assert.That(engine.UsePlace(PLAYER, "firin").IsSuccess, Is.True, "başarısız deneme hakkı yemez");
        }

        [Test]
        public void should_swapBreadForMoreValuableApples_when_greengrocerIsOpen()
        {
            Open("manav");
            Assert.That(engine.UsePlace(PLAYER, "manav").Error, Is.EqualTo(EconomyError.NotEnoughStock));
            Stock(ProductIds.BREAD, 6, 20m);
            Player.Inventory.Remove(ProductIds.APPLE);

            Assert.That(engine.UsePlace(PLAYER, "manav").IsSuccess, Is.True);

            Assert.That(Player.Inventory.ContainsKey(ProductIds.BREAD), Is.False);
            Assert.That(Player.Inventory[ProductIds.APPLE].Quantity, Is.EqualTo(3));
            Assert.That(Player.Inventory[ProductIds.APPLE].AverageCost, Is.EqualTo(40m), "ekmeğin maliyeti elmaya geçer");
        }

        [Test]
        public void should_lowerOnlyMyPriceUntilMorning_when_wholesalerIsCalled()
        {
            Open("santral");
            Apple.WholesalePrice = 105m;
            decimal before = engine.GetWholesalePrice(Player, Apple);

            CommandResult called = engine.UsePlace(PLAYER, "santral", ProductIds.APPLE);

            Assert.That(called.Amount, Is.EqualTo(engine.GetCallPrice(Apple)).And.LessThan(before));
            Assert.That(engine.BuyFromWholesaler(PLAYER, ProductIds.APPLE, 1).Amount, Is.EqualTo(called.Amount));
            Assert.That(engine.GetWholesalePrice(Rival, Apple), Is.EqualTo(before));
            engine.AdvanceDay();
            Assert.That(engine.GetWholesalePrice(Player, Apple), Is.EqualTo(Apple.WholesalePrice));
        }

        [TestCase("santral")]
        [TestCase("belediye")]
        [TestCase("garaj")]
        public void should_askForAProduct_when_workNeedsOne(string place)
        {
            Open(place);

            Assert.That(engine.UsePlace(PLAYER, place).Error, Is.EqualTo(EconomyError.WorkNotPossible));
            Assert.That(engine.UsePlace(PLAYER, place, ProductIds.GOLDEN_CROWN).Error, Is.EqualTo(EconomyError.WorkNotPossible));
        }

        [Test]
        public void should_sellMore_when_flyersAreOut() =>
            Assert.That(CountPlayerSales(true), Is.GreaterThan(CountPlayerSales(false) * 1.2));

        [Test]
        public void should_raiseThePriceForOneDay_when_dayIsDeclared()
        {
            Open("belediye");

            Assert.That(engine.UsePlace(PLAYER, "belediye", ProductIds.APPLE).IsSuccess, Is.True);

            Assert.That(engine.GetNewsFactor(ProductIds.APPLE), Is.EqualTo(1m + engine.Config.DeclaredDayImpact));
            Assert.That(engine.GetWorkChoices(Player, PlaceWork.DeclareDay).Select(product => product.Id), Does.Not.Contain(ProductIds.APPLE), "aynı mal üst üste ilan edilmez");
            engine.AdvanceDay();
            Assert.That(engine.State.News.Any(news => news.Headline.Contains("Elma Günü") && news.StartHour == 0 && engine.GetNewsFactor(ProductIds.APPLE) > 1.24m), Is.False);
        }

        [Test]
        public void should_bringMoneyLater_when_truckIsSent()
        {
            Open("garaj");
            Stock(ProductIds.APPLE, 14, 80m);
            decimal balance = Player.Balance, points = engine.GetSeasonScore(Player);

            CommandResult sent = engine.UsePlace(PLAYER, "garaj", ProductIds.APPLE);

            Assert.That(sent.Amount, Is.EqualTo(10 * engine.GetVillagePrice(Apple)), "kasaya on elma sığar");
            Assert.That(Player.Inventory[ProductIds.APPLE].Quantity, Is.EqualTo(4));
            Assert.That(Player.Balance, Is.EqualTo(balance));
            Assert.That(engine.GetSeasonScore(Player), Is.GreaterThan(points), "yoldaki mal da varlıktır");

            for (int hour = 0; hour < engine.Config.TruckHours; hour++)
            {
                engine.AdvanceHour();
            }

            Assert.That(Player.Balance, Is.EqualTo(balance + sent.Amount));
            EconomyEvent back = engine.DrainEvents().Single(item => item.Type == EconomyEventType.TruckReturned);
            Assert.That(back.Profit, Is.EqualTo(sent.Amount - 800m));
            Assert.That(engine.State.Traders.Sum(trader => trader.Balance), Is.EqualTo(engine.State.MoneyFlows.Values.Sum()));
        }

        [Test]
        public void should_startClean_when_seasonEndsWithATruckOnTheRoad()
        {
            Open("garaj");
            Open("firin");
            engine.State.Hour = engine.Config.SeasonHours - 1;
            engine.UsePlace(PLAYER, "garaj", ProductIds.APPLE);
            engine.UsePlace(PLAYER, "firin");

            engine.AdvanceHour();

            Assert.That(Player.Trips, Is.Empty);
            Assert.That(Player.Balance, Is.EqualTo(engine.Config.StartingBalance));
            Assert.That(engine.UsePlace(PLAYER, "firin").IsSuccess, Is.True, "yerler sezonla kapanmaz");
        }

        [TestCase("Ayşe", EconomyError.None)]
        [TestCase("A", EconomyError.InvalidName)]
        [TestCase("   ", EconomyError.InvalidName)]
        public void should_validateName_when_renaming(string name, EconomyError expected)
        {
            Assert.That(engine.RenameTrader(PLAYER, name).Error, Is.EqualTo(expected));
            Assert.That(Player.Name, Is.EqualTo(expected == EconomyError.None ? name : "Oyuncu"));
        }

        private static int CountPlayerSales(bool hasFlyers)
        {
            const int STOCK = 900;
            var market = new EconomyEngine(new EconomyConfig { MaxListingPriceRatio = 9m }, 7UL);
            market.AddTrader(PLAYER, "Oyuncu");
            market.AddTrader(RIVAL, "Rakip");
            market.AddTrader("third", "Üçüncü");
            market.FindTrader(PLAYER)!.Dreams.Add(new DreamProgress { DreamId = "okul", IsCompleted = true });
            foreach (Trader trader in market.State.Traders)
            {
                trader.Inventory[ProductIds.BREAD] = new InventoryItem { Quantity = STOCK, AverageCost = 1m };
                market.CreateListing(trader.Id, ProductIds.BREAD, STOCK, 20m);
            }

            for (int day = 0; day < 8; day++)
            {
                if (hasFlyers)
                {
                    Assert.That(market.UsePlace(PLAYER, "okul").IsSuccess, Is.True);
                }

                market.AdvanceDay();
            }

            return STOCK - market.State.Listings.Where(listing => listing.SellerId == PLAYER).Sum(listing => listing.Quantity);
        }

        private void Open(string dreamId) => Player.Dreams.Add(new DreamProgress { DreamId = dreamId, IsCompleted = true });

        private void Stock(string productId, int quantity, decimal cost = 1m) =>
            Player.Inventory[productId] = new InventoryItem { Quantity = quantity, AverageCost = cost };
    }
}

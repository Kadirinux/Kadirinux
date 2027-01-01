#nullable enable
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    /// <summary>Açılan her binanın ticarete kattığı.</summary>
    public sealed class PerkTests
    {
        private const string PLAYER = "player";
        private const string RIVAL = "rival";

        private EconomyEngine engine = null!;

        private Trader Player => engine.FindTrader(PLAYER)!;

        private Trader Rival => engine.FindTrader(RIVAL)!;

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 42UL);
            engine.AddTrader(PLAYER, "Oyuncu");
            engine.AddTrader(RIVAL, "Rakip");
            engine.DrainEvents();
        }

        [Test]
        public void should_giveEachBuildingItsOwnPerk_when_configured()
        {
            Assert.That(engine.Config.Dreams.All(dream => dream.Perk.Kind != PerkKind.None && dream.Perk.Amount > 0m), Is.True);
            Assert.That(engine.Config.Chapters.All(chapter => chapter.Perk.Kind == PerkKind.None), Is.True);
            Assert.That(engine.Config.Dreams.Select(dream => (dream.Perk.Kind, dream.Perk.ProductId)).Distinct().Count(), Is.GreaterThanOrEqualTo(engine.Config.Dreams.Count - 1));
        }

        [Test]
        public void should_giveFirstBatchAtOnce_when_bakeryOpens()
        {
            Fill("firin");

            Assert.That(Player.Inventory[ProductIds.BREAD].Quantity, Is.EqualTo((int)PerkOf("firin").Amount));
            Assert.That(engine.DrainEvents().Count(item => item.Type == EconomyEventType.MorningGoodsReceived), Is.EqualTo(1));
        }

        [Test]
        public void should_giveGoodsEveryMorning_when_bakeryIsOpen()
        {
            Open(Player, "firin");
            Player.Inventory.Clear();

            AdvanceDay();

            Assert.That(Player.Inventory[ProductIds.BREAD].Quantity, Is.EqualTo((int)PerkOf("firin").Amount));
            decimal marketPrice = engine.FindProduct(ProductIds.BREAD)!.CurrentPrice;
            Assert.That(Player.Inventory[ProductIds.BREAD].AverageCost, Is.LessThan(marketPrice), "hediyeyi piyasadan satmak kâr görünmeli");
        }

        [Test]
        public void should_neverOverfillStorage_when_morningGoodsArrive()
        {
            Open(Player, "firin");
            Player.Inventory[ProductIds.BREAD] = new InventoryItem { Quantity = engine.GetStorageCapacity(Player) - 5 - 3, AverageCost = 1m };
            Player.Inventory[ProductIds.APPLE] = new InventoryItem { Quantity = 5, AverageCost = 1m };

            AdvanceDay();

            Assert.That(engine.GetUsedStorage(Player), Is.EqualTo(engine.GetStorageCapacity(Player)));
        }

        [Test]
        public void should_takeNoListingFee_when_townHallIsOpen()
        {
            Assert.That(engine.GetListingFee(Player, 5, 100m), Is.GreaterThan(0m));

            Open(Player, "belediye");

            Assert.That(engine.GetListingFee(Player, 5, 100m), Is.Zero);
            Assert.That(engine.GetListingFee(Rival, 5, 100m), Is.GreaterThan(0m), "yalnızca açan kazanır");
            Assert.That(engine.CreateListing(PLAYER, ProductIds.APPLE, 5, 100m).Amount, Is.Zero);
        }

        [Test]
        public void should_chargeLessAtWholesaler_when_garageIsOpen()
        {
            ProductState apple = engine.FindProduct(ProductIds.APPLE)!;
            Open(Player, "garaj");

            CommandResult bought = engine.BuyFromWholesaler(PLAYER, apple.Id, 1);

            Assert.That(bought.Amount, Is.LessThan(engine.GetWholesalePrice(apple)));
            Assert.That(bought.Amount, Is.EqualTo(engine.GetWholesalePrice(Player, apple)));
            Assert.That(engine.GetWholesalePrice(Rival, apple), Is.EqualTo(engine.GetWholesalePrice(apple)));
        }

        [Test]
        public void should_nameEverySource_when_exchangeIsOpen()
        {
            Open(Player, "santral");
            for (int hour = 0; hour < 20 * engine.Config.HoursPerDay; hour++)
            {
                engine.AdvanceHour();
                Assert.That(engine.State.Rumors.All(rumor => rumor.SourceName.Length > 0), Is.True);
            }
        }

        [Test]
        public void should_sellMore_when_schoolIsOpen()
        {
            int before = CountPlayerSales(false), after = CountPlayerSales(true);

            Assert.That(after, Is.GreaterThan(before * 1.05), $"{before} satıştan {after} satışa");
        }

        [Test]
        public void should_keepPerks_when_seasonEnds()
        {
            Open(Player, "firin");
            while (engine.State.SeasonNumber == 1)
            {
                engine.AdvanceHour();
            }

            Assert.That(Player.Inventory[ProductIds.BREAD].Quantity, Is.EqualTo(engine.Config.StarterBreads + (int)PerkOf("firin").Amount));
        }

        [Test]
        public void should_completeDream_when_oldSaveGaveMoreThanNeeded()
        {
            Player.Dreams.Add(new DreamProgress { DreamId = "manav", Given = { [ProductIds.APPLE] = 15, [ProductIds.BREAD] = 20 } });

            engine.CompleteFilledDreams(PLAYER);

            Assert.That(engine.IsDreamCompleted(Player, "manav"), Is.True);
            Assert.That(engine.IsDreamCompleted(Player, "firin"), Is.False);
            Assert.That(engine.DrainEvents().Count(item => item.Type == EconomyEventType.DreamCompleted), Is.EqualTo(1));
        }

        [TestCase("Ayşe", EconomyError.None)]
        [TestCase("A", EconomyError.InvalidName)]
        [TestCase("   ", EconomyError.InvalidName)]
        public void should_validateName_when_renaming(string name, EconomyError expected)
        {
            Assert.That(engine.RenameTrader(PLAYER, name).Error, Is.EqualTo(expected));
            Assert.That(Player.Name, Is.EqualTo(expected == EconomyError.None ? name : "Oyuncu"));
        }

        private int CountPlayerSales(bool isSchoolOpen)
        {
            const int STOCK = 900;
            var market = new EconomyEngine(new EconomyConfig { MaxListingPriceRatio = 9m }, 7UL);
            market.AddTrader(PLAYER, "Oyuncu");
            market.AddTrader(RIVAL, "Rakip");
            market.AddTrader("third", "Üçüncü");
            foreach (Trader trader in market.State.Traders)
            {
                trader.Inventory[ProductIds.BREAD] = new InventoryItem { Quantity = STOCK, AverageCost = 1m };
                market.CreateListing(trader.Id, ProductIds.BREAD, STOCK, 20m);
            }

            if (isSchoolOpen)
            {
                Open(market.FindTrader(PLAYER)!, "okul");
            }

            for (int hour = 0; hour < 8 * market.Config.HoursPerDay; hour++)
            {
                market.AdvanceHour();
            }

            return STOCK - market.State.Listings.Where(listing => listing.SellerId == PLAYER).Sum(listing => listing.Quantity);
        }

        private BuildingPerk PerkOf(string dreamId) => engine.Config.Dreams.Single(dream => dream.Id == dreamId).Perk;

        private static void Open(Trader trader, string dreamId) => trader.Dreams.Add(new DreamProgress { DreamId = dreamId, IsCompleted = true });

        private void Fill(string dreamId)
        {
            foreach ((string productId, int quantity) in engine.Config.Dreams.Single(dream => dream.Id == dreamId).Needs)
            {
                Player.Inventory[productId] = new InventoryItem { Quantity = quantity, AverageCost = 1m };
                Assert.That(engine.ContributeToDream(PLAYER, dreamId, productId, quantity).IsSuccess, Is.True);
            }
        }

        private void AdvanceDay()
        {
            for (int hour = 0; hour < engine.Config.HoursPerDay; hour++)
            {
                engine.AdvanceHour();
            }
        }
    }
}

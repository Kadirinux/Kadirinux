#nullable enable
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    public sealed class EconomyTickTests
    {
        private const string TRADER = "trader";
        private EconomyEngine engine = null!;

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 7UL);
            engine.AddTrader(TRADER, "Tüccar");
        }

        // Taslaktaki ikinci hata: sıfırlama elma ve ekmeği siliyor, yerine bir şey vermiyordu.
        [Test]
        public void should_giveStarterPackAgain_when_newSeasonStarts()
        {
            Trader.Balance = 90000m;
            engine.BuyFromWholesaler(TRADER, ProductIds.CAR, 1);

            AdvanceToNewSeason();

            Assert.That(engine.State.SeasonNumber, Is.EqualTo(2));
            Assert.That(engine.State.Hour, Is.EqualTo(0));
            Assert.That(Trader.Balance, Is.EqualTo(1000m));
            Assert.That(Trader.Inventory[ProductIds.APPLE].Quantity, Is.EqualTo(5));
            Assert.That(Trader.Inventory[ProductIds.BREAD].Quantity, Is.EqualTo(5));
            Assert.That(Trader.Inventory.ContainsKey(ProductIds.CAR), Is.False);
            Assert.That(engine.State.Products.All(product => product.CurrentPrice == product.BasePrice), Is.True);
        }

        [Test]
        public void should_keepBrandAndCollectible_when_newSeasonStarts()
        {
            Trader.Balance = 400000m;
            string brandProductId = engine.CreateBrand(TRADER, "Marka", "Kahve", 1000m, "").CreatedId!;
            OpenCollectibleWindow();
            engine.BuyCollectible(TRADER, ProductIds.DIAMOND_SWORD);
            engine.BuyCollectible(TRADER, ProductIds.GOLDEN_CROWN);
            engine.CreateListing(TRADER, ProductIds.GOLDEN_CROWN, 1, 150000m);

            AdvanceToNewSeason();

            Assert.That(Trader.Inventory[ProductIds.DIAMOND_SWORD].Quantity, Is.EqualTo(1));
            Assert.That(Trader.Inventory[ProductIds.GOLDEN_CROWN].Quantity, Is.EqualTo(1), "ilandaki koleksiyon iade edilir");
            Assert.That(engine.ProduceBrandProduct(TRADER, brandProductId, 1).IsSuccess, Is.True);
        }

        [Test]
        public void should_countOnlyThisSeasonsCollectibles_when_rankingTraders()
        {
            Trader.Balance = 100000m;
            OpenCollectibleWindow();
            decimal before = engine.GetSeasonScore(Trader);
            engine.BuyCollectible(TRADER, ProductIds.DIAMOND_SWORD);
            Assert.That(engine.GetSeasonScore(Trader), Is.EqualTo(before), "koleksiyon almak sıralamayı düşürmez");

            AdvanceToNewSeason();

            Assert.That(engine.GetSeasonScore(Trader), Is.EqualTo(1600m));
        }

        [Test]
        public void should_sellCollectiblesOnlyInLastDays_when_windowOpens()
        {
            Trader.Balance = 500000m;
            Assert.That(
                engine.BuyCollectible(TRADER, ProductIds.DRAGON_EGG).Error,
                Is.EqualTo(EconomyError.CollectiblesClosed));

            OpenCollectibleWindow();

            Assert.That(engine.Day, Is.EqualTo(28));
            Assert.That(engine.BuyCollectible(TRADER, ProductIds.DRAGON_EGG).IsSuccess, Is.True);
        }

        [Test]
        public void should_sellToCustomers_when_priceIsFair()
        {
            engine.CreateListing(TRADER, ProductIds.APPLE, 5, 95m);

            Advance(48);

            Assert.That(engine.State.Listings, Is.Empty);
            Assert.That(engine.State.MoneyFlows[MoneyFlow.CustomerSale], Is.EqualTo(475m));
        }

        [Test]
        public void should_notSellToCustomers_when_priceIsTooHigh()
        {
            engine.CreateListing(TRADER, ProductIds.APPLE, 5, 300m);

            Advance(24);

            Assert.That(engine.State.Listings.Single().Quantity, Is.EqualTo(5));
        }

        // Taslakta don haberi elmayı ucuzlatıyordu; kıtlık artık fiyatı artırır.
        [TestCase(NewsKind.Scarcity, 1)]
        [TestCase(NewsKind.DemandBoom, 1)]
        [TestCase(NewsKind.Glut, -1)]
        [TestCase(NewsKind.DemandDrop, -1)]
        public void should_movePriceInNewsDirection_when_newsIsActive(NewsKind kind, int direction)
        {
            engine.Config.NewsIntervalHours = int.MaxValue; // yalnızca bu haber etkilesin
            engine.State.News.Add(new NewsItem { ProductId = ProductIds.PHONE, Kind = kind, Impact = 0.4m });

            Advance(24);

            ProductState phone = engine.FindProduct(ProductIds.PHONE)!;
            Assert.That((phone.CurrentPrice - phone.BasePrice) * direction, Is.GreaterThan(100m));
        }

        [Test]
        public void should_returnToBasePrice_when_newsExpires()
        {
            engine.Config.NewsIntervalHours = int.MaxValue;
            engine.Config.PressureStrength = 0m;
            engine.State.News.Add(new NewsItem { ProductId = ProductIds.PHONE, Kind = NewsKind.Glut, Impact = 0.4m });

            Advance(engine.Config.NewsDurationHours * 4);

            Assert.That(engine.FindProduct(ProductIds.PHONE)!.CurrentPrice, Is.EqualTo(1000m).Within(40m));
        }

        [Test]
        public void should_halveWholesaleQuota_when_productIsScarce()
        {
            ProductState phone = engine.FindProduct(ProductIds.PHONE)!;
            engine.State.News.Add(new NewsItem { ProductId = phone.Id, Kind = NewsKind.Scarcity, Impact = 0.2m });

            Assert.That(engine.GetRemainingQuota(Trader, phone), Is.EqualTo(phone.DailyQuota / 2));
        }

        [Test]
        public void should_taxOnlyWealthAboveExemption_when_weekEnds()
        {
            engine.AddTrader("poor", "Yeni");
            Trader.Balance = 50000m;

            Advance(7 * 24);

            // Tüccarın 5 elma ve 5 ekmeği de varlığa girer, bu yüzden vergi 400'ün biraz üstündedir.
            Assert.That(engine.State.MoneyFlows[MoneyFlow.Tax], Is.EqualTo(-406m).Within(5m));
            Assert.That(engine.FindTrader("poor")!.Balance, Is.EqualTo(1000m));
        }

        [Test]
        public void should_giveGoods_when_traderIsBroke()
        {
            Trader.Balance = 0m;
            Trader.Inventory.Clear();

            Advance(24);

            Assert.That(engine.GetSeasonScore(Trader), Is.GreaterThan(250m));
            Assert.That(engine.DrainEvents().Any(item => item.Type == EconomyEventType.AidReceived), Is.True);
        }

        [Test]
        public void should_offerAffordableOrders_when_dayStarts()
        {
            Advance(24);

            Assert.That(Trader.Orders, Is.Not.Empty);
            foreach (DailyOrder order in Trader.Orders)
            {
                ProductState product = engine.FindProduct(order.ProductId)!;
                Assert.That(engine.GetWholesalePrice(product) * order.Quantity, Is.LessThanOrEqualTo(Trader.Balance));
                Assert.That(order.Reward, Is.GreaterThan(engine.GetWholesalePrice(product) * order.Quantity));
            }
        }

        private Trader Trader => engine.FindTrader(TRADER)!;

        private void OpenCollectibleWindow() =>
            engine.State.Hour = (engine.Config.SeasonDays - engine.Config.CollectibleWindowDays) * engine.Config.HoursPerDay;

        private void AdvanceToNewSeason() => Advance(engine.HoursUntilSeasonEnd);

        private void Advance(int hours)
        {
            for (int hour = 0; hour < hours; hour++)
            {
                engine.AdvanceHour();
            }
        }
    }
}

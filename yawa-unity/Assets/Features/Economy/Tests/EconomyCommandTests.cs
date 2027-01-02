#nullable enable
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    public sealed class EconomyCommandTests
    {
        private const string SELLER = "seller";
        private const string BUYER = "buyer";
        private EconomyEngine engine = null!;

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 42UL);
            engine.AddTrader(SELLER, "Satıcı");
            engine.AddTrader(BUYER, "Alıcı");
        }

        [Test]
        public void should_giveMoneyAndGoods_when_traderJoins()
        {
            Assert.That(Seller.Balance, Is.EqualTo(1000m));
            Assert.That(GetQuantity(Seller, ProductIds.APPLE), Is.EqualTo(5));
            Assert.That(GetQuantity(Seller, ProductIds.BREAD), Is.EqualTo(5));
            Assert.That(Seller.Orders, Has.Count.GreaterThan(0));
        }

        [TestCase("")]
        [TestCase(" a ")]
        [TestCase("bu isim izin verilenden uzun")]
        [TestCase("satır\nsonu")]
        public void should_rejectTrader_when_nameIsInvalid(string name) =>
            AssertError(engine.AddTrader("other", name), EconomyError.InvalidName);

        // Taslaktaki ana hata: bu dört ürün oyuna hiçbir yoldan girmiyordu.
        [TestCase(ProductIds.PHONE)]
        [TestCase(ProductIds.COMPUTER)]
        [TestCase(ProductIds.GOLD)]
        [TestCase(ProductIds.CAR)]
        public void should_obtainProduct_when_boughtFromWholesaler(string productId)
        {
            Give(Seller, 50000m);
            decimal before = Seller.Balance;
            decimal price = engine.GetWholesalePrice(engine.FindProduct(productId)!);

            CommandResult result = engine.BuyFromWholesaler(SELLER, productId, 1);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(GetQuantity(Seller, productId), Is.EqualTo(1));
            Assert.That(Seller.Balance, Is.EqualTo(before - price));
        }

        [Test]
        public void should_rejectPurchase_when_wholesaleRuleIsBroken()
        {
            AssertError(engine.BuyFromWholesaler(SELLER, ProductIds.CAR, 1), EconomyError.NotEnoughBalance);
            AssertError(engine.BuyFromWholesaler(SELLER, ProductIds.BREAD, 0), EconomyError.InvalidQuantity);
            AssertError(engine.BuyFromWholesaler(SELLER, ProductIds.BREAD, -3), EconomyError.InvalidQuantity);
            AssertError(engine.BuyFromWholesaler(SELLER, "yok", 1), EconomyError.ProductNotFound);
            AssertError(engine.BuyFromWholesaler("yok", ProductIds.BREAD, 1), EconomyError.TraderNotFound);
            AssertError(engine.BuyFromWholesaler(SELLER, ProductIds.GOLDEN_CROWN, 1), EconomyError.NotSoldByWholesaler);
        }

        [Test]
        public void should_limitDailyPurchases_when_quotaIsUsed()
        {
            Give(Seller, 100000m);
            int quota = engine.FindProduct(ProductIds.PHONE)!.DailyQuota;

            Assert.That(engine.BuyFromWholesaler(SELLER, ProductIds.PHONE, quota).IsSuccess, Is.True);
            AssertError(engine.BuyFromWholesaler(SELLER, ProductIds.PHONE, 1), EconomyError.QuotaExceeded);

            AdvanceDays(1);
            Assert.That(engine.GetRemainingQuota(Seller, engine.FindProduct(ProductIds.PHONE)!), Is.GreaterThan(0));
        }

        [Test]
        public void should_moveGoodsToListing_when_listed()
        {
            CommandResult result = engine.CreateListing(SELLER, ProductIds.APPLE, 5, 100m);

            Listing listing = engine.FindListing(result.CreatedId!)!;
            Assert.That(listing.Quantity, Is.EqualTo(5));
            Assert.That(Seller.Inventory.ContainsKey(ProductIds.APPLE), Is.False);
            Assert.That(Seller.Balance, Is.EqualTo(990m), "500 Yawa'lık ilanın ücreti %2 = 10 Yawa");
        }

        // Taslaktaki sabit ücret, ekmeğin bütün değerine eşitti.
        [Test]
        public void should_keepBreadProfitable_when_listingFeeIsProportional()
        {
            engine.BuyFromWholesaler(SELLER, ProductIds.BREAD, 10);
            decimal revenue = 10 * 20m;
            decimal cost = (10 * engine.GetWholesalePrice(engine.FindProduct(ProductIds.BREAD)!)) + engine.GetListingFee(10, 20m);

            Assert.That(revenue, Is.GreaterThan(cost));
        }

        [Test]
        public void should_allowListing_when_traderHasGoodsButNoMoney()
        {
            Give(Seller, -Seller.Balance);

            Assert.That(engine.CreateListing(SELLER, ProductIds.APPLE, 1, 100m).IsSuccess, Is.True);
            Assert.That(Seller.Balance, Is.EqualTo(0m));
        }

        [TestCase(-100)]
        [TestCase(0)]
        [TestCase(20)]
        [TestCase(310)]
        [TestCase(100.5)]
        public void should_rejectListing_when_priceIsInvalid(decimal price) =>
            AssertError(engine.CreateListing(SELLER, ProductIds.APPLE, 1, price), EconomyError.InvalidPrice);

        [Test]
        public void should_rejectListing_when_stockOrSlotIsMissing()
        {
            AssertError(engine.CreateListing(SELLER, ProductIds.APPLE, 6, 100m), EconomyError.NotEnoughStock);
            AssertError(engine.CreateListing(SELLER, ProductIds.PHONE, 1, 1000m), EconomyError.NotEnoughStock);

            engine.BuyFromWholesaler(SELLER, ProductIds.BREAD, 20);
            for (int index = 0; index < engine.Config.MaxListingsPerTrader; index++)
            {
                Assert.That(engine.CreateListing(SELLER, ProductIds.BREAD, 1, 20m).IsSuccess, Is.True);
            }

            AssertError(engine.CreateListing(SELLER, ProductIds.BREAD, 1, 20m), EconomyError.TooManyListings);
        }

        [Test]
        public void should_returnGoodsWithOriginalCost_when_listingIsCancelled()
        {
            string listingId = engine.CreateListing(SELLER, ProductIds.APPLE, 5, 100m).CreatedId!;

            AssertError(engine.CancelListing(BUYER, listingId), EconomyError.NotOwner);
            Assert.That(engine.CancelListing(SELLER, listingId).IsSuccess, Is.True);

            Assert.That(Seller.Inventory[ProductIds.APPLE].Quantity, Is.EqualTo(5));
            Assert.That(Seller.Inventory[ProductIds.APPLE].AverageCost, Is.EqualTo(100m));
            AssertError(engine.CancelListing(SELLER, listingId), EconomyError.ListingNotFound);
        }

        [Test]
        public void should_transferMoneyAndGoods_when_partOfListingIsBought()
        {
            string listingId = engine.CreateListing(SELLER, ProductIds.APPLE, 5, 120m).CreatedId!;
            decimal sellerBefore = Seller.Balance;

            Assert.That(engine.BuyListing(BUYER, listingId, 2).IsSuccess, Is.True);

            Assert.That(Buyer.Balance, Is.EqualTo(760m));
            Assert.That(Seller.Balance, Is.EqualTo(sellerBefore + 240m));
            Assert.That(GetQuantity(Buyer, ProductIds.APPLE), Is.EqualTo(7));
            Assert.That(engine.FindListing(listingId)!.Quantity, Is.EqualTo(3));
        }

        [Test]
        public void should_rejectListingPurchase_when_ruleIsBroken()
        {
            string listingId = engine.CreateListing(SELLER, ProductIds.APPLE, 5, 300m).CreatedId!;

            AssertError(engine.BuyListing(SELLER, listingId, 1), EconomyError.OwnListing);
            AssertError(engine.BuyListing(BUYER, listingId, 6), EconomyError.InvalidQuantity);
            AssertError(engine.BuyListing(BUYER, listingId, 0), EconomyError.InvalidQuantity);
            AssertError(engine.BuyListing(BUYER, listingId, 4), EconomyError.NotEnoughBalance);
            AssertError(engine.BuyListing(BUYER, "yok", 1), EconomyError.ListingNotFound);
        }

        [TestCase(120, 18)]
        [TestCase(80, -22)]
        public void should_reportProfitOrLoss_when_listingIsSold(decimal price, decimal expectedProfit)
        {
            // Hediye elmanın maliyeti 100; ücret de maliyete girer.
            string listingId = engine.CreateListing(SELLER, ProductIds.APPLE, 1, price).CreatedId!;
            engine.DrainEvents();

            engine.BuyListing(BUYER, listingId, 1);

            EconomyEvent sale = engine.DrainEvents().Single(item => item.Type == EconomyEventType.ListingSold);
            Assert.That(sale.TraderId, Is.EqualTo(SELLER));
            Assert.That(sale.CounterpartyId, Is.EqualTo(BUYER));
            Assert.That(sale.Profit, Is.EqualTo(expectedProfit));
        }

        [Test]
        public void should_payRewardOnce_when_orderIsCompleted()
        {
            var order = new DailyOrder { Id = "test", ProductId = ProductIds.APPLE, Quantity = 5, Reward = 625m };
            Seller.Orders.Add(order);

            Assert.That(engine.CompleteOrder(SELLER, "test").IsSuccess, Is.True);

            Assert.That(Seller.Balance, Is.EqualTo(1625m));
            Assert.That(GetQuantity(Seller, ProductIds.APPLE), Is.EqualTo(0));
            AssertError(engine.CompleteOrder(SELLER, "test"), EconomyError.OrderAlreadyCompleted);
            AssertError(engine.CompleteOrder(BUYER, "test"), EconomyError.OrderNotFound);
        }

        [Test]
        public void should_letOwnerProduce_when_brandExists()
        {
            string productId = CreateBrand();
            ProductState product = engine.FindProduct(productId)!;
            decimal before = Seller.Balance;

            CommandResult result = engine.ProduceBrandProduct(SELLER, productId, 3);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(GetQuantity(Seller, productId), Is.EqualTo(4), "kuruluş ürünü + 3 üretim");
            Assert.That(before - Seller.Balance, Is.EqualTo(3 * engine.GetProductionCost(product)));
            AssertError(engine.ProduceBrandProduct(BUYER, productId, 1), EconomyError.NotOwner);
            AssertError(engine.ProduceBrandProduct(SELLER, productId, product.DailyQuota), EconomyError.QuotaExceeded);
        }

        [Test]
        public void should_rejectBrand_when_ruleIsBroken()
        {
            AssertError(engine.CreateBrand(SELLER, "Marka", "Kahve", 1000m, ""), EconomyError.NotEnoughBalance);
            AssertError(engine.CreateBrand(SELLER, "Marka", "Kahve", 10000000m, ""), EconomyError.InvalidPrice);
            AssertError(engine.CreateBrand(SELLER, "", "Kahve", 1000m, ""), EconomyError.InvalidName);

            CreateBrand();
            AssertError(engine.CreateBrand(BUYER, "marka", "kahve", 1000m, ""), EconomyError.NameAlreadyUsed);
        }

        [Test]
        public void should_payRoyalty_when_someoneElseResellsBrandProduct()
        {
            string productId = CreateBrand();
            Give(Buyer, 10000m);
            string firstId = engine.CreateListing(SELLER, productId, 1, 1000m).CreatedId!;
            engine.BuyListing(BUYER, firstId, 1);
            string resaleId = engine.CreateListing(BUYER, productId, 1, 2000m).CreatedId!;
            engine.AddTrader("third", "Üçüncü");
            Give(engine.FindTrader("third")!, 10000m);
            decimal creatorBefore = Seller.Balance;
            decimal resellerBefore = Buyer.Balance;

            engine.BuyListing("third", resaleId, 1);

            Assert.That(Seller.Balance - creatorBefore, Is.EqualTo(100m));
            Assert.That(Buyer.Balance - resellerBefore, Is.EqualTo(1900m));
        }

        private Trader Seller => engine.FindTrader(SELLER)!;

        private Trader Buyer => engine.FindTrader(BUYER)!;

        private static int GetQuantity(Trader trader, string productId) =>
            trader.Inventory.TryGetValue(productId, out InventoryItem? item) ? item.Quantity : 0;

        private static void Give(Trader trader, decimal amount) => trader.Balance += amount;

        private static void AssertError(CommandResult result, EconomyError expected) =>
            Assert.That(result.Error, Is.EqualTo(expected));

        private string CreateBrand()
        {
            Give(Seller, 50000m);
            return engine.CreateBrand(SELLER, "Marka", "Kahve", 1000m, "coffee").CreatedId!;
        }

        private void AdvanceDays(int days)
        {
            for (int hour = 0; hour < days * engine.Config.HoursPerDay; hour++)
            {
                engine.AdvanceHour();
            }
        }
    }
}

#nullable enable
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    /// <summary>Değişen toptancı fiyatı, söylenti, depo sınırı, kelepir ve sevgi puanı.</summary>
    public sealed class MarketDecisionTests
    {
        private const string TRADER = "trader";
        private EconomyEngine engine = null!;

        private Trader Trader => engine.FindTrader(TRADER)!;

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 11UL);
            engine.AddTrader(TRADER, "Tüccar");
            engine.DrainEvents();
        }

        [Test]
        public void should_offerGoodAndBadDays_when_weeksPass()
        {
            ProductState apple = engine.FindProduct(ProductIds.APPLE)!;
            var ratios = Enumerable.Range(0, 28).Select(_ =>
            {
                Advance(24);
                return engine.GetWholesalePrice(apple) / apple.CurrentPrice;
            }).ToList();

            Assert.That(ratios.Min(), Is.LessThan(0.85m), "bazı günler kelepir");
            Assert.That(ratios.Max(), Is.GreaterThan(1m), "bazı günler piyasadan pahalı");
        }

        [Test]
        public void should_keepWholesalePriceAllDay_when_marketMoves()
        {
            ProductState apple = engine.FindProduct(ProductIds.APPLE)!;
            Advance(24);
            decimal morning = engine.GetWholesalePrice(apple);
            engine.State.News.Add(new NewsItem { ProductId = apple.Id, Kind = NewsKind.DemandBoom, Impact = 0.5m, StartHour = engine.State.Hour });

            Advance(20);

            Assert.That(engine.GetWholesalePrice(apple), Is.EqualTo(morning));
            Assert.That(apple.CurrentPrice, Is.GreaterThan(morning));
        }

        [Test]
        public void should_useWholeNumbers_when_monthIsPlayed()
        {
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Oyuncu", 3UL);
            var player = new StrategyPlayer(Strategy.Rote, world.Engine);
            for (int hour = 0; hour < 600; hour++)
            {
                player.PlayHour();
                world.AdvanceHour();
                Assert.That(world.Engine.State.Traders.All(trader => IsWhole(trader.Balance)), Is.True);
                Assert.That(world.Engine.State.Listings.All(listing => IsWhole(listing.UnitPrice)), Is.True);
                Assert.That(world.Engine.State.Products.All(product => IsWhole(product.CurrentPrice) && IsWhole(product.WholesalePrice)), Is.True);
            }
        }

        // Yarım Yawa'dan küçük hareketler yuvarlanıp kaybolsaydı ekmek hep 20 kalırdı.
        [Test]
        public void should_moveCheapGoods_when_hourlyChangeIsBelowOneYawa()
        {
            engine.Config.NewsIntervalHours = int.MaxValue;
            engine.State.News.Add(new NewsItem { ProductId = ProductIds.BREAD, Kind = NewsKind.Scarcity, Impact = 0.2m });

            Advance(40);

            Assert.That(engine.FindProduct(ProductIds.BREAD)!.CurrentPrice, Is.GreaterThanOrEqualTo(22m));
        }

        [Test]
        public void should_hearRumorBeforeEvent_when_newsComes()
        {
            Advance(engine.Config.NewsIntervalHours * 6);
            var events = engine.DrainEvents();

            foreach (EconomyEvent news in events.Where(item => item.Type == EconomyEventType.NewsPublished && item.ProductId != null))
            {
                Assert.That(
                    events.Any(item => item.Type == EconomyEventType.RumorHeard && item.ProductId == news.ProductId && item.Hour == news.Hour - engine.Config.RumorLeadHours),
                    Is.True);
            }

            Assert.That(events.Count(item => item.Type == EconomyEventType.RumorHeard), Is.GreaterThan(2));
        }

        [TestCase(1)]
        [TestCase(0)]
        public void should_resolveRumorWithReason_when_dayPasses(int reliability)
        {
            engine.Config.NewsIntervalHours = int.MaxValue;
            engine.State.Rumors.Add(new Rumor { Id = "r", ProductId = ProductIds.APPLE, Kind = NewsKind.Scarcity, Reliability = reliability, DueHour = 24 });

            Advance(23);
            Assert.That(engine.State.News, Is.Empty);
            Advance(1);

            NewsItem news = engine.State.News.Single();
            NewsTemplate template = NewsCatalog.Find(ProductIds.APPLE, NewsKind.Scarcity);
            Assert.That(engine.State.Rumors, Is.Empty);
            Assert.That(news.Headline, Is.EqualTo(reliability == 1 ? template.Headline : template.FalseAlarm));
            Assert.That(engine.GetNewsFactor(ProductIds.APPLE), reliability == 1 ? Is.GreaterThan(1m) : Is.EqualTo(1m));
        }

        [Test]
        public void should_keepPromise_when_expertAndGossipSpeakManyTimes()
        {
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Oyuncu", 5UL);
            int[] told = new int[2];
            int[] cameTrue = new int[2];
            for (int hour = 0; hour < 24 * 29 * 8; hour++)
            {
                var due = world.Engine.State.Rumors.Where(rumor => rumor.DueHour == world.Engine.State.Hour + 1).ToList();
                world.AdvanceHour();
                foreach (Rumor rumor in due.Where(_ => world.Engine.State.Hour != 0))
                {
                    int source = rumor.SourceName.Length > 0 ? 1 : 0;
                    told[source]++;
                    cameTrue[source] += world.Engine.State.News.Exists(news => news.ProductId == rumor.ProductId && news.Kind == rumor.Kind) ? 1 : 0;
                }
            }

            Assert.That((double)cameTrue[1] / told[1], Is.EqualTo(0.85d).Within(0.06d), "kasabalının sözü");
            Assert.That((double)cameTrue[0] / told[0], Is.EqualTo(0.5d).Within(0.1d), "çarşı dedikodusu");
        }

        [Test]
        public void should_haveEveryText_when_templateMovesMarket()
        {
            foreach (NewsTemplate template in NewsCatalog.Templates.Where(template => template.ProductId != null))
            {
                Assert.That(template.Rumor, Is.Not.Empty);
                Assert.That(template.FalseAlarm, Is.Not.Empty);
                Assert.That(NewsCatalog.GetExpert(template.ProductId!), Is.Not.Empty);
            }
        }

        [Test]
        public void should_countShelfAndListings_when_measuringStorage()
        {
            int before = engine.GetUsedStorage(Trader);
            engine.CreateListing(TRADER, ProductIds.APPLE, 3, 100m);

            Assert.That(before, Is.EqualTo(10));
            Assert.That(engine.GetUsedStorage(Trader), Is.EqualTo(before), "tezgâhtaki mal da yer kaplar");
        }

        [Test]
        public void should_rejectEveryPurchase_when_storageIsFull()
        {
            engine.AddTrader("other", "Komşu");
            string listingId = engine.CreateListing("other", ProductIds.APPLE, 2, 100m).CreatedId!;
            Trader.Balance = 100000m;
            Trader.Inventory[ProductIds.BREAD] = new InventoryItem { Quantity = 45, AverageCost = 18m };

            Assert.That(engine.GetRoomFor(Trader, ProductIds.APPLE), Is.EqualTo(0));
            Assert.That(engine.BuyFromWholesaler(TRADER, ProductIds.APPLE, 1).Error, Is.EqualTo(EconomyError.StorageFull));
            Assert.That(engine.BuyListing(TRADER, listingId, 1).Error, Is.EqualTo(EconomyError.StorageFull));
            Assert.That(engine.MakeOffer(TRADER, listingId, 1, 90m).Error, Is.EqualTo(EconomyError.StorageFull));
        }

        [Test]
        public void should_growStorage_when_buildingOpens()
        {
            int before = engine.GetStorageCapacity(Trader);
            Trader.Dreams.Add(new DreamProgress { DreamId = "firin", IsCompleted = true });

            Assert.That(engine.GetStorageCapacity(Trader), Is.EqualTo(before + engine.Config.StoragePerDream));
        }

        [Test]
        public void should_showAffordableBargain_when_marketOpens()
        {
            const int SEED_COUNT = 20;
            for (ulong seed = 1; seed <= SEED_COUNT; seed++)
            {
                SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Oyuncu", seed);
                world.OpenMarket(6);
                ProductState apple = world.Engine.FindProduct(ProductIds.APPLE)!;

                Assert.That(
                    world.Engine.State.Listings.Exists(listing => listing.ProductId == apple.Id && listing.UnitPrice < world.Engine.GetWholesalePrice(apple)),
                    Is.True,
                    $"tohum {seed}");
            }
        }

        [Test]
        public void should_bargainBelowWholesale_when_listingIsOld()
        {
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Oyuncu", 9UL);
            ProductState apple = world.Engine.FindProduct(ProductIds.APPLE)!;
            BotPersonality seller = BotRoster.Default[0];
            Listing listing = world.Engine.FindListing(world.Engine.CreateListing(seller.TraderId, apple.Id, 2, 112m).CreatedId!)!;
            listing.UnitCost = 86m;
            var bot = new BotTrader(world.Engine, seller, new DeterministicRandom(1UL));
            decimal fresh = bot.GetLowestPrice(listing);

            listing.CreatedAtHour -= 8;

            Assert.That(fresh, Is.InRange(88m, 93m));
            Assert.That(bot.GetLowestPrice(listing), Is.LessThan(engine.GetWholesalePrice(apple)));
        }

        [Test]
        public void should_countDonationMoreThanItsPrice_when_rankingTraders()
        {
            Trader.Dreams.Add(new DreamProgress { DreamId = "firin", IsCompleted = true });
            decimal before = engine.GetSeasonPoints(Trader);

            engine.ContributeToDream(TRADER, "firin_kurabiye", ProductIds.BREAD, 5);

            // 5 ekmek 100 Yawa eder: varlıktan 10 puan düşer, bağıştan 30 puan gelir.
            Assert.That(engine.GetSeasonPoints(Trader), Is.EqualTo(before + 20m));
        }

        [Test]
        public void should_countOrders_when_rankingTraders()
        {
            Trader.Orders.Add(new DailyOrder { Id = "test", ProductId = ProductIds.APPLE, Quantity = 5, Reward = 600m });

            engine.CompleteOrder(TRADER, "test");

            Assert.That(engine.GetOrderPoints(Trader), Is.EqualTo(60m));
        }

        [Test]
        public void should_startPointsAgain_when_seasonEnds()
        {
            Trader.Dreams.Add(new DreamProgress { DreamId = "firin", IsCompleted = true });
            engine.ContributeToDream(TRADER, "firin_kurabiye", ProductIds.BREAD, 5);

            Advance(engine.HoursUntilSeasonEnd);

            Assert.That(engine.GetDonationPoints(Trader), Is.EqualTo(0m));
            Assert.That(engine.GetDreamGiven(Trader, "firin_kurabiye", ProductIds.BREAD), Is.EqualTo(5), "verilen mal kasabada kalır");
        }

        [Test]
        public void should_earnLessFromSideGameThanTrade_when_seasonIsPlayed()
        {
            var config = new EconomyConfig();
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Oyuncu", 2UL);
            var player = new StrategyPlayer(Strategy.Rote, world.Engine);
            decimal sideGameTotal = 0m;
            for (int hour = 0; hour < 25 * config.HoursPerDay; hour++)
            {
                if (hour % config.HoursPerDay == 0)
                {
                    sideGameTotal += world.Engine.GetSideGameDailyLimit(world.Player);
                }

                player.PlayHour();
                world.AdvanceHour();
            }

            decimal traded = world.Engine.GetSeasonScore(world.Player) - config.StartingBalance;
            Assert.That(sideGameTotal, Is.InRange(traded * 0.1m, traded * 0.6m));
        }

        private static bool IsWhole(decimal amount) => amount == decimal.Truncate(amount);

        private void Advance(int hours)
        {
            for (int hour = 0; hour < hours; hour++)
            {
                engine.AdvanceHour();
            }
        }
    }
}

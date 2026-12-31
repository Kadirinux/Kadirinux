using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Yawa.Economy;
using Yawa.Session;
using Yawa.Shared.Art;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Tests.EditMode
{
    public sealed class EconomyGameSessionTests
    {
        private const int HoursPerSeason = 720;

        private EconomyGameSession session = null!;
        private List<SessionNotice> notices = null!;
        private int changeCount;

        [SetUp]
        public void SetUp()
        {
            session = EconomyGameSession.CreateNew("Tüccar", 7UL);
            notices = new List<SessionNotice>();
            changeCount = 0;
            session.Changed += () => changeCount++;
            session.NoticeRaised += notices.Add;
        }

        [Test]
        public void NewGame_ShowsStarterPackOrdersAndRivals()
        {
            Assert.That(session.Current.Balance, Is.EqualTo(1000m));
            Assert.That(session.Current.GetQuantity("elma"), Is.EqualTo(5));
            Assert.That(session.Current.Orders, Is.Not.Empty);
            Assert.That(session.Current.Traders.Count, Is.EqualTo(6));
            Assert.That(notices, Is.Empty);
        }

        [Test]
        public async Task Restock_MovesMoneyAndGoods()
        {
            decimal unitPrice = Find("elma").Supply!.UnitPrice;

            ActionResult result = await session.RestockAsync("elma", 2);

            Assert.That(result.IsSuccess, Is.True, result.Message);
            Assert.That(session.Current.Balance, Is.EqualTo(1000m - (2 * unitPrice)));
            Assert.That(session.Current.GetQuantity("elma"), Is.EqualTo(7));
            Assert.That(changeCount, Is.EqualTo(1));
        }

        [Test]
        public async Task Contribute_CompletesTheDream_AndSaysSo()
        {
            await session.RestockAsync("ekmek", 5);
            await session.ContributeAsync("firin", "ekmek", 10);
            Assert.That(FindDream("firin").Progress, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(notices.Any(notice => notice.Kind == SessionNoticeKind.DreamCompleted), Is.False);

            ActionResult result = await session.ContributeAsync("firin", "elma", 2);

            Assert.That(result.IsSuccess, Is.True, result.Message);
            Assert.That(FindDream("firin").IsCompleted, Is.True);
            Assert.That(session.Current.GetQuantity("elma"), Is.EqualTo(3));
            Assert.That(notices.Count(notice => notice.Kind == SessionNoticeKind.DreamCompleted), Is.EqualTo(1));
        }

        [Test]
        public async Task Contribute_ToAClosedDream_KeepsTheGoods()
        {
            ActionResult result = await session.ContributeAsync("meydan", "ekmek", 1);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.Not.Empty);
            Assert.That(session.Current.GetQuantity("ekmek"), Is.EqualTo(5));
        }

        [Test]
        public async Task FailedAction_ExplainsAndChangesNothing()
        {
            ActionResult result = await session.RestockAsync("araba", 1);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Does.Contain("Paran yetmiyor"));
            Assert.That(changeCount, Is.Zero);
        }

        [Test]
        public void NewGame_StartsWithOpenMarket()
        {
            Assert.That(session.Current.Listings, Is.Not.Empty);
            Assert.That(session.Current.Season.Day, Is.EqualTo(1));
        }

        [Test]
        public async Task CreateListing_ExplainsAllowedPriceRange()
        {
            ActionResult result = await session.CreateListingAsync("elma", 1, 10000m);

            Assert.That(result.IsSuccess, Is.False);
            var config = new EconomyConfig();
            decimal price = Find("elma").CurrentPrice;
            Assert.That(result.Message, Is.EqualTo(
                $"Fiyat {YawaFormat.Amount(price * config.MinListingPriceRatio)} ile {YawaFormat.Money(price * config.MaxListingPriceRatio)} arasında olmalı."));
        }

        [Test]
        public async Task ListingQuote_MatchesWhatTheEngineCharges()
        {
            decimal cost = session.Current.Inventory.Single(item => item.ProductId == "elma").AverageCost;
            ListingQuote quote = session.GetListingQuote("elma", 5, 90m);

            await session.CreateListingAsync("elma", 5, 90m);

            Assert.That(session.Current.Balance, Is.EqualTo(1000m - quote.Fee));
            Assert.That(quote.Profit, Is.EqualTo(((90m - cost) * 5) - quote.Fee));
            Assert.That(quote.Outlook, Is.EqualTo(SaleOutlook.Quick));
            Assert.That(session.GetListingQuote("ekmek", 1, 50m).Outlook, Is.EqualTo(SaleOutlook.Unlikely));
        }

        [Test]
        public async Task CancelListing_ReturnsGoods()
        {
            await session.CreateListingAsync("elma", 5, 120m);
            ListingView mine = session.Current.Listings.Single(listing => listing.IsMine);

            Assert.That((await session.CancelListingAsync(mine.Id)).IsSuccess, Is.True);
            Assert.That(session.Current.GetQuantity("elma"), Is.EqualTo(5));
        }

        [Test]
        public async Task CheapListing_SellsAndReportsLoss()
        {
            await session.CreateListingAsync("elma", 5, 50m);

            AdvanceHours(48);

            Assert.That(session.Current.Listings.Any(listing => listing.IsMine), Is.False);
            SessionNotice loss = notices.First(notice => notice.Kind == SessionNoticeKind.SoldWithLoss);
            Assert.That(loss.ProductId, Is.EqualTo("elma"));
            Assert.That(loss.Message, Does.Contain("Zarar"));
        }

        [Test]
        public void Tick_AdvancesOnlyAfterFullHour()
        {
            TimeSpan before = session.Current.Season.Remaining;

            session.Tick(TimeSpan.FromTicks(EconomyGameSession.RealTimePerHour.Ticks / 2));
            Assert.That(changeCount, Is.Zero);

            session.Tick(TimeSpan.FromTicks(EconomyGameSession.RealTimePerHour.Ticks / 2));
            Assert.That(changeCount, Is.EqualTo(1));
            Assert.That(session.Current.Season.Remaining, Is.EqualTo(before - TimeSpan.FromHours(1)));
        }

        [Test]
        public void Tick_DoesNotRunMarketWhilePhoneSleeps()
        {
            session.Tick(TimeSpan.FromHours(8));

            Assert.That(changeCount, Is.EqualTo(1));
        }

        [Test]
        public void SeasonEnd_IsAnnouncedOnceAndShowcaseOpensBefore()
        {
            AdvanceHours(HoursPerSeason - EconomyGameSession.OPENING_HOURS - 1);
            Assert.That(session.Current.Season.IsShowcaseOpen, Is.True);
            Assert.That(Find("altin_tac").Supply, Is.Not.Null);

            AdvanceHours(1);
            Assert.That(notices.Count(notice => notice.Kind == SessionNoticeKind.SeasonEnded), Is.EqualTo(1));
            Assert.That(session.Current.Season.Number, Is.EqualTo(2));
            Assert.That(Find("altin_tac").Supply, Is.Null);
        }

        [Test]
        public async Task ToggleFollow_SwitchesStateAndRejectsSelf()
        {
            await session.ToggleFollowAsync("bot_kaya");
            Assert.That(session.Current.Traders.Single(trader => trader.Id == "bot_kaya").IsFollowed, Is.True);

            await session.ToggleFollowAsync("bot_kaya");
            Assert.That(session.Current.Traders.Single(trader => trader.Id == "bot_kaya").IsFollowed, Is.False);
            Assert.That((await session.ToggleFollowAsync(SinglePlayerWorld.PLAYER_ID)).IsSuccess, Is.False);
        }

        [Test]
        public async Task ProfitableSales_BringFollowersMoreSlowlyEachTime()
        {
            Assert.That(session.Current.FollowerCount, Is.Zero);
            for (int day = 0; day < 40; day++)
            {
                if (session.Current.GetQuantity("elma") == 0)
                {
                    await session.RestockAsync("elma", 1);
                }

                await session.CreateListingAsync("elma", 1, Math.Round(Find("elma").CurrentPrice * 1.05m));
                AdvanceHours(12);
            }

            List<SessionNoticeKind> kinds = notices.Select(notice => notice.Kind).ToList();
            int firstSale = kinds.IndexOf(SessionNoticeKind.SoldWithProfit);
            int sales = kinds.Count(kind => kind == SessionNoticeKind.SoldWithProfit);
            int followers = kinds.Count(kind => kind == SessionNoticeKind.FollowerGained);
            Assert.That(firstSale, Is.Not.Negative);
            Assert.That(kinds.IndexOf(SessionNoticeKind.FollowerGained), Is.EqualTo(firstSale + 1), "İlk satış ilk takipçiyi getirmeli.");
            Assert.That(session.Current.FollowerCount, Is.EqualTo(followers));

            // 1. takipçi 1 satışta, 2. takipçi 1+2, 3. takipçi 1+2+3 satışta gelir.
            Assert.That(sales, Is.GreaterThanOrEqualTo(followers * (followers + 1) / 2));
            Assert.That(followers, Is.GreaterThanOrEqualTo(2));
            Assert.That(session.Current.Traders.Single(trader => trader.IsMe).IsFollower, Is.False);

            Assert.That(EconomyGameSession.Load(session.CreateSave()).Current.FollowerCount, Is.EqualTo(followers));
        }

        [Test]
        public async Task CreateBrand_RequiresBalance()
        {
            BrandRequest.TryCreate("Kaya", "Kalem", 500m, out BrandRequest? request, out _);

            Assert.That((await session.CreateBrandAsync(request!)).IsSuccess, Is.False);
        }

        [Test]
        public void EveryConfiguredProduct_HasItsOwnDrawing() =>
            Assert.That(session.Current.Products.Select(product => product.IconKey), Is.EquivalentTo(ProductArt.KnownProductIds));

        [Test]
        public async Task SaveAndLoad_ContinuesIdentically()
        {
            string folder = CreateFolder();
            try
            {
                var store = new GameSaveStore(Path.Combine(folder, "kayit.json"));
                await session.ToggleFollowAsync("bot_ates");
                await session.CreateListingAsync("elma", 2, 112m);
                AdvanceHours(100);
                store.Write(session.CreateSave());
                store.Write(session.CreateSave());

                EconomyGameSession loaded = store.LoadSession(out Exception? problem)!;
                AdvanceHours(200);
                Advance(loaded, 200);

                Assert.That(problem, Is.Null);
                Assert.That(loaded.Current.Balance, Is.EqualTo(session.Current.Balance));
                Assert.That(
                    loaded.Current.Products.Select(product => product.CurrentPrice),
                    Is.EqualTo(session.Current.Products.Select(product => product.CurrentPrice)));
                Assert.That(loaded.Current.Traders.Single(trader => trader.Id == "bot_ates").IsFollowed, Is.True);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [TestCase("{ bozuk")]
        [TestCase("")]
        [TestCase("{\"Version\":99}")]
        [TestCase("{\"Version\":1}")]
        public void BrokenSave_IsSetAsideAndReported(string content)
        {
            string folder = CreateFolder();
            try
            {
                string path = Path.Combine(folder, "kayit.json");
                File.WriteAllText(path, content);

                Assert.That(new GameSaveStore(path).LoadSession(out Exception? problem), Is.Null);
                Assert.That(problem, Is.Not.Null);
                Assert.That(File.Exists(path), Is.False);
                Assert.That(File.ReadAllText(path + ".bozuk"), Is.EqualTo(content));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        private static string CreateFolder() =>
            Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;

        private static void Advance(EconomyGameSession target, int hours)
        {
            for (int hour = 0; hour < hours; hour++)
            {
                target.Tick(EconomyGameSession.RealTimePerHour);
            }
        }

        private void AdvanceHours(int hours) => Advance(session, hours);

        private ProductView Find(string productId) => session.Current.FindProduct(productId)!;

        private DreamView FindDream(string id) => session.Current.Dreams.Single(dream => dream.Id == id);
    }
}

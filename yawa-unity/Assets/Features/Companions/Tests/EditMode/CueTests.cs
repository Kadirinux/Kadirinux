using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Yawa.Companions.Core;
using Yawa.Session;
using Yawa.Shared.Contracts;

namespace Yawa.Companions.Tests
{
    /// <summary>Eşlikçilerin gerçek ekonomiyle birlikte doğru olayı ve tutarı söylediğini denetler.</summary>
    public sealed class CueTests
    {
        private const string Apple = "elma";
        private const int SeasonHours = 720;

        [Test]
        public async Task Sale_WithProfit_TellsWhatEnteredTheTill()
        {
            EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", 7UL);
            List<SessionNotice> notices = Listen(session);
            await session.CreateListingAsync(Apple, 1, 10.5m);
            AdvanceUntil(session, notices, SessionNoticeKind.SoldWithProfit);

            SessionNotice sale = notices.First(item => item.Kind == SessionNoticeKind.SoldWithProfit);
            Assert.That(CompanionCues.FromNotice(sale, session.Current, out EventDetails details), Is.EqualTo(CompanionEvent.Sold));
            Assert.That(details.TryGet(Slot.Price, out string price) && price == "10,5", Is.True, price);
        }

        [TestCase(1, CompanionEvent.SmallLoss)]
        [TestCase(5, CompanionEvent.BigLoss)]
        public async Task Sale_WithLoss_ChoosesSpeakerBySize(int quantity, CompanionEvent expected)
        {
            EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", 7UL);
            await session.CreateListingAsync(Apple, quantity, 5m);
            var loss = new SessionNotice(SessionNoticeKind.SoldWithLoss, string.Empty, Apple, 5m * quantity, -5.1m * quantity);

            Assert.That(CompanionCues.FromNotice(loss, session.Current, out EventDetails details), Is.EqualTo(expected));
            Assert.That(details.TryGet(Slot.BoughtFor, out string cost), Is.True);
            Assert.That(cost, Is.EqualTo(TurkishFormat.Number(10.1 * quantity)));
        }

        [TestCase("10,5", CompanionEvent.Listed)]
        [TestCase("20", CompanionEvent.Overpriced)]
        public async Task Listing_WarnsOnlyWhenNobodyWouldBuy(string price, CompanionEvent expected)
        {
            EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", 7UL);
            await session.CreateListingAsync(Apple, 1, price == "20" ? 20m : 10.5m);
            Assert.That(CompanionCues.FromListing(session, Apple, out _), Is.EqualTo(expected));
        }

        [Test]
        public void WholeSeason_EveryNoticeHasACue_AndNewsMatchesTrend()
        {
            EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", 3UL);
            var seen = new HashSet<CompanionEvent>();
            session.NoticeRaised += notice =>
            {
                CompanionEvent cue = CompanionCues.FromNotice(notice, session.Current, out _);
                seen.Add(cue);
                if (notice.Kind != SessionNoticeKind.NewsPublished || notice.ProductId.Length == 0) return;
                // Sezon aynı saatte biterse haber listesi temizlenmiş olur; o zaman yön uydurulmamalı.
                PriceTrend? trend = session.Current.News.FirstOrDefault(item => item.ProductId == notice.ProductId)?.Trend;
                CompanionEvent expected = trend == PriceTrend.Rising ? CompanionEvent.NewsUp
                    : trend == PriceTrend.Falling ? CompanionEvent.NewsDown : CompanionEvent.News;
                Assert.That(cue, Is.EqualTo(expected));
            };
            for (int hour = 0; hour < SeasonHours; hour++) session.Tick(EconomyGameSession.RealTimePerHour);
            Assert.That(seen, Does.Contain(CompanionEvent.SeasonEnded).And.Contain(CompanionEvent.NewsUp).And.Contain(CompanionEvent.NewsDown));
        }

        /// <summary>Öğreticideki ilk ilan (önerilen fiyattan) kâr etmeli ve çoğu oyuncuda bekleme süresi dolmadan satılmalı.</summary>
        [Test]
        public async Task TutorialSale_IsProfitable_AndUsuallyQuick()
        {
            const int Games = 100, TutorialWaitHours = 6;
            int quick = 0;
            for (ulong seed = 1; seed <= Games; seed++)
            {
                EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", seed);
                List<SessionNotice> notices = Listen(session);
                decimal cost = session.Current.Inventory.First(item => item.ProductId == Apple).AverageCost;
                decimal price = PriceAdvice.Suggest(session.Current.FindProduct(Apple).CurrentPrice, cost);
                Assert.That(session.GetListingQuote(Apple, 1, price).Profit, Is.GreaterThan(0m));
                await session.CreateListingAsync(Apple, 1, price);
                for (int hour = 0; hour < TutorialWaitHours; hour++) session.Tick(EconomyGameSession.RealTimePerHour);
                if (notices.Any(item => item.Kind == SessionNoticeKind.SoldWithProfit)) quick++;
            }

            Assert.That(quick, Is.GreaterThanOrEqualTo(80), "Satış beklemesi çoğu oyuncuda zaman aşımına uğruyor.");
        }

        private static List<SessionNotice> Listen(IGameSession session)
        {
            var notices = new List<SessionNotice>();
            session.NoticeRaised += notices.Add;
            return notices;
        }

        private static void AdvanceUntil(IGameSession session, List<SessionNotice> notices, SessionNoticeKind kind)
        {
            for (int hour = 0; hour < SeasonHours && notices.All(item => item.Kind != kind); hour++)
                session.Tick(EconomyGameSession.RealTimePerHour);
        }
    }
}

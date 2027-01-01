using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Yawa.Session;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    /// <summary>Oyuncu geri dönünce: satışlar özet olur, saat oyunu bozamaz.</summary>
    public sealed class ComeBackTests
    {
        private static readonly DateTimeOffset Evening = new DateTimeOffset(2026, 12, 31, 20, 0, 0, TimeSpan.Zero);

        private EconomyGameSession session = null!;
        private List<SessionNotice> notices = null!;

        [SetUp]
        public async Task SetUp()
        {
            session = EconomyGameSession.CreateNew("Tüccar", 7UL);
            await session.RestockAsync("ekmek", 20);
            await session.CreateListingAsync("ekmek", 25, 19m);
            GameSave save = session.CreateSave(Evening);
            session = EconomyGameSession.Load(save);
            notices = new List<SessionNotice>();
            session.NoticeRaised += notices.Add;
        }

        [Test]
        public void LongAbsence_SellsSome_AndTellsItOnce()
        {
            decimal balance = session.Current.Balance;

            AwayReport? report = session.ComeBack(Evening.AddHours(12));

            Assert.That(report, Is.Not.Null);
            AwaySale sale = report!.Sales.Single();
            Assert.That(sale.ProductName, Is.EqualTo("Ekmek"));
            Assert.That(sale.Quantity, Is.InRange(1, 25));
            Assert.That(session.Current.Balance, Is.EqualTo(balance + report.Total));
            Assert.That(notices.Any(notice => notice.Kind == SessionNoticeKind.SoldWithProfit || notice.Kind == SessionNoticeKind.SoldWithLoss), Is.False, "satışlar ayrıca bildirim olmaz");
            Assert.That(session.ComeBack(Evening.AddHours(12)), Is.Null);
        }

        [TestCase(0)]
        [TestCase(5)]
        [TestCase(-600)]
        public void ShortOrBackwardsAbsence_ChangesNothing(int minutes)
        {
            decimal balance = session.Current.Balance;

            Assert.That(session.ComeBack(Evening.AddMinutes(minutes)), Is.Null);
            Assert.That(session.Current.Balance, Is.EqualTo(balance));
        }

        [Test]
        public void MovingTheClockBackAndForth_DoesNotSellTwice()
        {
            session.ComeBack(Evening.AddDays(300));
            decimal balance = session.Current.Balance;

            session.ComeBack(Evening);
            AwayReport? second = session.ComeBack(Evening.AddDays(300));

            Assert.That(second!.Sales, Is.Empty);
            Assert.That(session.Current.Balance, Is.EqualTo(balance));
        }

        [Test]
        public void OldSaveWithoutTime_IsNotAnAbsence()
        {
            GameSave save = session.CreateSave();
            save.SavedAt = 0;

            Assert.That(EconomyGameSession.Load(save).ComeBack(Evening.AddYears(1)), Is.Null);
        }

        [Test]
        public void SeasonRecap_SaysWhatStaysAndWhatResets()
        {
            Assert.That(session.GetLastSeason(), Is.Null);
            while (session.Current.Season.Number == 1)
            {
                session.Tick(EconomyGameSession.RealTimePerHour);
            }

            SeasonRecapView recap = session.GetLastSeason()!;
            Assert.That(recap.Number, Is.EqualTo(1));
            Assert.That(recap.Rank, Is.InRange(1, recap.TraderCount));
            Assert.That(recap.ResetBalance, Is.GreaterThan(0m));
            Assert.That(recap.KeptFollowers, Is.EqualTo(session.Current.FollowerCount));
        }
    }
}

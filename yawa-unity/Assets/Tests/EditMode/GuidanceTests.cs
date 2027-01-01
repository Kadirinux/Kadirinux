using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Yawa.Economy;
using Yawa.Feed.Core;
using Yawa.Session;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    /// <summary>Yeni oyuncunun yolu: sıradaki iş önerisi, oyunun yavaş yavaş açılması ve adını sonra yazması.</summary>
    public sealed class GuidanceTests
    {
        private EconomyGameSession session = null!;

        [SetUp]
        public void SetUp() => session = EconomyGameSession.CreateNew("Esnaf", 7UL);

        [Test]
        public async Task FollowingTheSuggestions_OpensTheBakeryWithoutSelling()
        {
            var kinds = new List<StepKind>();
            while (!Unfolding.IsSettled(session.Current))
            {
                NextStep step = NextStep.Choose(session.Current);
                kinds.Add(step.Kind);
                Assert.That(kinds.Count, Is.LessThan(8), string.Join(", ", kinds));
                ActionResult result = step.Kind == StepKind.Give
                    ? await session.ContributeAsync(step.DreamId, step.ProductId, step.Quantity)
                    : await session.RestockAsync(step.ProductId, step.Quantity);
                Assert.That(result.IsSuccess, Is.True, result.Message);
            }

            Assert.That(kinds, Is.EqualTo(new[] { StepKind.Give, StepKind.Give, StepKind.Buy, StepKind.Give }));
            Assert.That(session.Current.Balance, Is.GreaterThan(800m), "ilk bina sermayeyi bitirmemeli");
            Assert.That(session.Current.GetQuantity(ProductIds.BREAD), Is.GreaterThan(0), "fırının ilk somunları");
        }

        [Test]
        public void EverySeed_LetsTheFirstBuildingOpenInMinutes()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                session = EconomyGameSession.CreateNew("Esnaf", seed);
                for (int tap = 0; tap < 6 && !Unfolding.IsSettled(session.Current); tap++)
                {
                    NextStep step = NextStep.Choose(session.Current);
                    _ = step.Kind == StepKind.Give
                        ? session.ContributeAsync(step.DreamId, step.ProductId, step.Quantity)
                        : session.RestockAsync(step.ProductId, step.Quantity);
                }

                Assert.That(Unfolding.IsSettled(session.Current), Is.True, $"tohum {seed}");
            }
        }

        [Test]
        public void Suggestion_NeverSpendsMoreThanHalfTheMoney()
        {
            EconomyGameSession poor = WithPlayer(player =>
            {
                player.Inventory.Clear();
                player.Balance = 100m;
            });

            NextStep step = NextStep.Choose(poor.Current);

            Assert.That(step.Kind, Is.EqualTo(StepKind.Buy));
            Assert.That(step.Cost, Is.LessThanOrEqualTo(50m));
        }

        [Test]
        public void Suggestion_SaysSellOrEarn_WhenMoneyIsShort()
        {
            EconomyGameSession broke = WithPlayer(player =>
            {
                player.Inventory.Clear();
                player.Balance = 5m;
            });
            EconomyGameSession stocked = WithPlayer(player =>
            {
                player.Inventory.Clear();
                player.Inventory[ProductIds.PHONE] = new InventoryItem { Quantity = 1, AverageCost = 900m };
                player.Balance = 5m;
            });

            Assert.That(NextStep.Choose(broke.Current).Kind, Is.EqualTo(StepKind.Earn));
            Assert.That(NextStep.Choose(stocked.Current).Kind, Is.EqualTo(StepKind.Sell));
        }

        [Test]
        public void Suggestion_SkipsTheWholesaler_WhenItIsDearToday()
        {
            EconomyGameSession dear = WithState(state =>
            {
                state.Traders.Single(trader => trader.Id == SinglePlayerWorld.PLAYER_ID).Inventory.Clear();
                foreach (ProductState product in state.Products)
                {
                    product.WholesalePrice = product.CurrentPrice * 1.1m;
                }
            });

            Assert.That(NextStep.Choose(dear.Current).Kind, Is.EqualTo(StepKind.Earn));
        }

        [Test]
        public void Suggestion_IsSilent_WhenTheWholeTownIsOpen()
        {
            var config = new EconomyConfig();
            EconomyGameSession done = WithPlayer(player => player.Dreams.AddRange(config.Dreams.Concat(config.Chapters)
                .Select(dream => new DreamProgress { DreamId = dream.Id, IsCompleted = true })));

            Assert.That(NextStep.Choose(done.Current).Kind, Is.EqualTo(StepKind.None));
        }

        [Test]
        public void NewPlayer_SeesOnlyBreadAndApple_AndMoreGoodsComeWithTheTown()
        {
            Assert.That(GetNearIds(session.Current), Is.EquivalentTo(new[] { ProductIds.BREAD, ProductIds.APPLE }));

            EconomyGameSession later = WithPlayer(player => player.Dreams.Add(new DreamProgress { DreamId = "firin", IsCompleted = true }));

            Assert.That(GetNearIds(later.Current), Does.Contain(ProductIds.PHONE));
            Assert.That(GetNearIds(later.Current), Does.Not.Contain(ProductIds.CAR));
        }

        [Test]
        public void RichPlayer_SeesEveryGood_EvenWithoutGiving()
        {
            EconomyGameSession rich = WithPlayer(player => player.Balance = 50000m);

            Assert.That(GetNearIds(rich.Current), Does.Contain(ProductIds.CAR));
        }

        [Test]
        public void Rename_KeepsListingsAndRejectsBadNames()
        {
            session.CreateListingAsync(ProductIds.APPLE, 2, 100m);

            Assert.That(session.RenamePlayer(" ").IsSuccess, Is.False);
            Assert.That(session.RenamePlayer("Ayşe").IsSuccess, Is.True);

            Assert.That(session.Current.PlayerName, Is.EqualTo("Ayşe"));
            Assert.That(session.Current.Listings.Single(listing => listing.IsMine).SellerName, Is.EqualTo("Ayşe"));
        }

        [Test]
        public void MorningGift_IsToldInOneSentence()
        {
            EconomyGameSession opened = WithPlayer(player => player.Dreams.AddRange(new[] { "firin", "manav" }
                .Select(id => new DreamProgress { DreamId = id, IsCompleted = true })));
            var gifts = new List<string>();
            opened.NoticeRaised += notice =>
            {
                if (notice.Kind == SessionNoticeKind.GiftReceived)
                {
                    gifts.Add(notice.Message);
                }
            };

            for (int hour = 0; hour < 24; hour++)
            {
                opened.Tick(EconomyGameSession.RealTimePerHour);
            }

            Assert.That(gifts, Is.EqualTo(new[] { "Kasabadan sabah hediyesi: 8 ekmek ve 3 elma." }));
        }

        [Test]
        public void OldSave_WithOverfilledDream_CelebratesOnTheNextHour()
        {
            EconomyGameSession old = WithPlayer(player => player.Dreams.Add(new DreamProgress
            {
                DreamId = "manav",
                Given = { [ProductIds.APPLE] = 15, [ProductIds.BREAD] = 20 },
            }));
            var kinds = new List<SessionNoticeKind>();
            old.NoticeRaised += notice => kinds.Add(notice.Kind);

            old.Tick(EconomyGameSession.RealTimePerHour);

            Assert.That(kinds, Does.Contain(SessionNoticeKind.DreamCompleted));
        }

        private static IEnumerable<string> GetNearIds(GameSnapshot now) =>
            now.Products.Where(product => Unfolding.IsNear(now, product)).Select(product => product.Id);

        private EconomyGameSession WithPlayer(Action<Trader> change) =>
            WithState(state => change(state.Traders.Single(trader => trader.Id == SinglePlayerWorld.PLAYER_ID)));

        private EconomyGameSession WithState(Action<EconomyState> change)
        {
            GameSave save = session.CreateSave();
            change(save.Economy);
            return EconomyGameSession.Load(save);
        }
    }
}

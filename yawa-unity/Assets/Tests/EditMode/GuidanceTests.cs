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

        /// <summary>Yalnızca "sıradaki iş" düğmesine basan oyuncu; fiyatı ekranın önerdiği gibi bırakır.</summary>
        private static async Task<ActionResult?> Follow(EconomyGameSession game)
        {
            NextStep step = NextStep.Choose(game.Current);
            switch (step.Kind)
            {
                case StepKind.Sell:
                    decimal cost = game.Current.Inventory.Single(item => item.ProductId == step.ProductId).AverageCost;
                    return await game.CreateListingAsync(step.ProductId, step.Quantity, PriceAdvice.Suggest(game.Current.FindProduct(step.ProductId)!.CurrentPrice, cost));
                case StepKind.Buy:
                    return await game.RestockAsync(step.ProductId, step.Quantity);
                case StepKind.Reprice:
                    return await game.CancelListingAsync(step.TargetId);
                case StepKind.Order:
                    return await game.CompleteOrderAsync(step.TargetId);
                case StepKind.Visit:
                    DreamView place = game.Current.Dreams.Single(dream => dream.Id == step.TargetId);
                    return await game.UsePlaceAsync(step.TargetId, place.Work.Choices.FirstOrDefault()?.ProductId ?? string.Empty);
                case StepKind.Bargain:
                    OfferView? offer = game.Current.Offers.FirstOrDefault(item => !item.IsMine && item.ListingId == step.TargetId);
                    decimal price = game.Current.Listings.Single(listing => listing.Id == step.TargetId).UnitPrice;
                    return offer != null ? await game.AnswerOfferAsync(offer.Id, true) : await game.MakeOfferAsync(step.TargetId, 1, Math.Round(price * 0.93m));
                default:
                    return null;
            }
        }

        [Test]
        public async Task EverySeed_OpensTheTown_WhenOnlyTheSuggestedButtonIsPressed()
        {
            var firstHours = new List<int>();
            var openCounts = new List<int>();
            for (ulong seed = 1; seed <= 10; seed++)
            {
                session = EconomyGameSession.CreateNew("Esnaf", seed);
                int firstHour = 0;
                for (int hour = 1; hour <= 20 * 24; hour++)
                {
                    for (int tap = 0; tap < 4; tap++)
                    {
                        StepKind kind = NextStep.Choose(session.Current).Kind;
                        ActionResult? result = await Follow(session);

                        // Teklif botun sınırının altında kalabilir, fiyat o an değişmiş olabilir; öneri yine de uygulanabilir olmalı.
                        Assert.That(result == null || result.IsSuccess, Is.True, $"tohum {seed}, saat {hour}, {kind}: {result?.Message}");
                    }

                    session.Tick(EconomyGameSession.RealTimePerHour);
                    firstHour = firstHour == 0 && Unfolding.IsSettled(session.Current) ? hour : firstHour;
                }

                firstHours.Add(firstHour);
                openCounts.Add(session.Current.Dreams.Count(dream => dream.IsCompleted && dream.PlaceDreamId.Length == 0));
            }

            TestContext.Progress.WriteLine($"ilk yer (oyun saati): {string.Join(" ", firstHours)}; 20 günde açılan: {string.Join(" ", openCounts)}");
            Assert.That(firstHours.Max(), Is.InRange(1, 24), "ilk yer en geç ilk oyun gününde açılmalı");
            Assert.That(openCounts.Min(), Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void FirstSuggestion_IsToSellTheBreadInHand()
        {
            NextStep step = NextStep.Choose(session.Current);

            Assert.That((step.Kind, step.DreamId, step.ProductId), Is.EqualTo((StepKind.Sell, "firin", ProductIds.BREAD)));
        }

        [Test]
        public void Suggestion_PointsToTheOpenPlace_WhileGoodsWaitOnTheStall()
        {
            EconomyGameSession opened = WithPlayer(player =>
            {
                player.Dreams.Add(new DreamProgress { DreamId = "firin", IsCompleted = true });
                player.Inventory.Remove(ProductIds.BREAD);
            });
            opened.CreateListingAsync(ProductIds.APPLE, 5, 100m);

            NextStep step = NextStep.Choose(opened.Current);
            Assert.That((step.Kind, step.TargetId), Is.EqualTo((StepKind.Visit, "firin")));

            opened.UsePlaceAsync("firin");
            Assert.That(NextStep.Choose(opened.Current).Kind, Is.Not.EqualTo(StepKind.Visit), "yapılan iş yeniden önerilmez");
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
        public void Suggestion_SaysEarn_WhenThereIsNeitherMoneyNorGoods()
        {
            EconomyGameSession broke = WithPlayer(player =>
            {
                player.Inventory.Clear();
                player.Balance = 5m;
            });

            Assert.That(NextStep.Choose(broke.Current).Kind, Is.EqualTo(StepKind.Earn));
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
            Assert.That(NextStep.Choose(done.Current).Kind, Is.EqualTo(StepKind.Visit), "kasaba açıkken de her gün işi vardır");

            EconomyGameSession rested = WithPlayer(player =>
            {
                player.Dreams.AddRange(config.Dreams.Concat(config.Chapters).Select(dream => new DreamProgress { DreamId = dream.Id, IsCompleted = true }));
                player.WorkUsedToday = config.Dreams.ToDictionary(dream => dream.Id, _ => 2);
            });
            Assert.That(NextStep.Choose(rested.Current).Kind, Is.EqualTo(StepKind.None));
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
        public async Task Truck_TellsWhatItEarned_WhenItComesBack()
        {
            EconomyGameSession opened = WithPlayer(player => player.Dreams.Add(new DreamProgress { DreamId = "garaj", IsCompleted = true }));
            var trips = new List<SessionNotice>();
            opened.NoticeRaised += notice =>
            {
                if (notice.Kind == SessionNoticeKind.TruckReturned)
                {
                    trips.Add(notice);
                }
            };
            WorkChoiceView choice = opened.Current.Dreams.Single(dream => dream.Id == "garaj").Work.Choices.Single(item => item.ProductId == ProductIds.APPLE);

            Assert.That((await opened.UsePlaceAsync("garaj", ProductIds.APPLE)).IsSuccess, Is.True);
            Assert.That(opened.Current.Dreams.Single(dream => dream.Id == "garaj").Work.HoursLeft, Is.GreaterThan(0));
            for (int hour = 0; hour < 6; hour++)
            {
                opened.Tick(EconomyGameSession.RealTimePerHour);
            }

            Assert.That(trips.Single().Amount, Is.EqualTo(choice.After).And.GreaterThan(choice.Before));
            Assert.That(trips.Single().Message, Does.StartWith("Kamyon döndü! 5 elma köyde "));
        }

        [Test]
        public void OldSave_GetsItsHalfDonationBack_AndKeepsOpenedPlaces()
        {
            EconomyGameSession old = WithPlayer(player => player.Dreams.AddRange(new[]
            {
                new DreamProgress { DreamId = "firin", IsCompleted = true, Given = { [ProductIds.BREAD] = 10, [ProductIds.APPLE] = 2 } },
                new DreamProgress { DreamId = "manav", Given = { [ProductIds.APPLE] = 7 } },
            }));

            Assert.That(old.Current.GetQuantity(ProductIds.APPLE), Is.EqualTo(12));
            Assert.That(old.Current.Dreams.Single(dream => dream.Id == "firin").Work.UsesLeft, Is.EqualTo(1));
        }

        [Test]
        public void PlaceOpenedWhileAway_IsStillCelebrated()
        {
            DateTimeOffset start = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
            session.CreateListingAsync(ProductIds.BREAD, 5, 18m);
            EconomyGameSession returned = EconomyGameSession.Load(session.CreateSave(start));
            var kinds = new List<SessionNoticeKind>();
            returned.NoticeRaised += notice => kinds.Add(notice.Kind);

            returned.ComeBack(start.AddHours(9));

            Assert.That(kinds, Is.EqualTo(new[] { SessionNoticeKind.DreamCompleted }));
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

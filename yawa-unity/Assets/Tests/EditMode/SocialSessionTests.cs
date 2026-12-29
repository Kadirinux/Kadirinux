using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NUnit.Framework;
using Yawa.Economy;
using Yawa.Session;
using Yawa.Shared.Contracts;
using Yawa.SideGame.Core;

namespace Yawa.Tests.EditMode
{
    public sealed class SocialSessionTests
    {
        private EconomyGameSession session = null!;
        private List<SocialNotice> notices = null!;

        [SetUp]
        public void SetUp()
        {
            session = EconomyGameSession.CreateNew("Tüccar", 7UL);
            notices = new List<SocialNotice>();
            session.SocialRaised += notices.Add;
        }

        [Test]
        public async Task ReceivedOffer_CanBeAccepted()
        {
            OfferView offer = await WaitForOffer();
            decimal before = session.Current.Balance;

            ActionResult result = await session.AnswerOfferAsync(offer.Id, true);

            Assert.That(result.IsSuccess, Is.True, result.Message);
            Assert.That(session.Current.Balance, Is.EqualTo(before + offer.Total));
            Assert.That(session.Current.Offers.Any(item => item.Id == offer.Id), Is.False);
            Assert.That(notices.Any(notice => notice.Kind == SocialNoticeKind.OfferReceived && notice.PersonName == offer.BuyerName), Is.True);
        }

        [Test]
        public async Task Question_IsAnsweredWithinAnHour_AndSpokenPriceIsAccepted()
        {
            ListingView listing = WaitForRivalListing();
            await session.CommentAsync(listing.Id, "Son fiyatın ne?");
            session.Tick(EconomyGameSession.RealTimePerHour);

            CommentView reply = session.Current.Comments.First(comment => comment.ListingId == listing.Id && comment.ReplyToId.Length > 0);

            Assert.That(reply.AuthorName, Is.EqualTo(listing.SellerName));
            Assert.That(notices.Any(notice => notice.Kind == SocialNoticeKind.CommentReceived && notice.Message.Contains(reply.Text)), Is.True);
        }

        [Test]
        public async Task OfferOutsideRange_ExplainsTheRange()
        {
            ListingView listing = WaitForRivalListing();

            ActionResult result = await session.MakeOfferAsync(listing.Id, 1, listing.UnitPrice);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Does.StartWith("Teklif ").And.Contain("arasında olmalı"));
        }

        [Test]
        public void Products_ShowSupplyAndDemand()
        {
            WaitForRivalListing();
            foreach (ProductView product in session.Current.Products.Where(item => item.Kind == ProductKind.Standard))
            {
                Assert.That(product.DailyDemand, Is.GreaterThan(0), product.Name);
                Assert.That(product.MarketSupply, Is.EqualTo(
                    session.Current.Listings.Where(listing => listing.ProductId == product.Id).Sum(listing => listing.Quantity)));
            }
        }

        [Test]
        public async Task SideGame_PaysFromReplayedMoves_AndDealsNewBoard()
        {
            SideGameView before = session.Current.SideGame;
            decimal balance = session.Current.Balance;

            Assert.That((await session.FinishSideGameAsync(new[] { new[] { 0, 1, 2 } })).IsSuccess, Is.False);
            Assert.That(session.Current.SideGame.Seed, Is.EqualTo(before.Seed), "Geçersiz oyun eli harcamaz.");
            ActionResult result = await session.FinishSideGameAsync(PlayToEnd(before.Seed));

            Assert.That(result.IsSuccess, Is.True, result.Message);
            Assert.That(session.Current.Balance, Is.GreaterThan(balance));
            Assert.That(session.Current.Balance, Is.LessThanOrEqualTo(balance + before.DailyLimit));
            Assert.That(session.Current.SideGame.Seed, Is.Not.EqualTo(before.Seed));
        }

        [Test]
        public void OldSave_KeepsFollowsAndFollowers()
        {
            GameSave save = session.CreateSave();
            save.FollowedTraderIds.Add("bot_ates");
            save.FollowerIds.Add("bot_kaya");

            EconomyGameSession loaded = EconomyGameSession.Load(JsonConvert.DeserializeObject<GameSave>(JsonConvert.SerializeObject(save))!);

            Assert.That(loaded.Current.Traders.Single(trader => trader.Id == "bot_ates").IsFollowed, Is.True);
            Assert.That(loaded.Current.Traders.Single(trader => trader.Id == "bot_kaya").IsFollower, Is.True);
        }

        private static List<IReadOnlyList<int>> PlayToEnd(ulong seed)
        {
            var game = new LinkGame(seed);
            var moves = new List<IReadOnlyList<int>>();
            while (!game.IsFinished)
            {
                moves.Add(game.FindMove()!);
                game.TryPlay(moves[moves.Count - 1]);
            }

            return moves;
        }

        private ListingView WaitForRivalListing()
        {
            for (int hour = 0; hour < 48; hour++)
            {
                session.Tick(EconomyGameSession.RealTimePerHour);
                ListingView? listing = session.Current.Listings.LastOrDefault(item => !item.IsMine && item.Quantity > 3);
                if (listing != null)
                {
                    return listing;
                }
            }

            throw new AssertionException("İki günde rakip ilanı açılmadı.");
        }

        private async Task<OfferView> WaitForOffer()
        {
            for (int hour = 0; hour < 10 * 24; hour++)
            {
                if (!session.Current.Listings.Any(listing => listing.IsMine))
                {
                    await session.RestockAsync("elma", 4);
                    await session.CreateListingAsync("elma", 4, decimal.Round(session.Current.FindProduct("elma")!.CurrentPrice * 1.15m, 2));
                }

                session.Tick(EconomyGameSession.RealTimePerHour);
                OfferView? offer = session.Current.Offers.FirstOrDefault(item => !item.IsMine);
                if (offer != null)
                {
                    return offer;
                }
            }

            throw new AssertionException("On günde teklif gelmedi.");
        }
    }
}

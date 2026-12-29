using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NUnit.Framework;
using Yawa.Shared.Contracts;
using Yawa.SideGame.Core;

namespace Yawa.Online.Tests
{
    /// <summary>Gerçek istemci, gerçek SQL. Sunucuyu supabase/tests/run_e2e.sh kurar.</summary>
    [Category("EndToEnd")]
    public sealed class EndToEndTests
    {
        private readonly List<OnlineGameSession> sessions = new List<OnlineGameSession>();

        [TearDown]
        public void TearDown()
        {
            sessions.ForEach(session => session.Dispose());
            sessions.Clear();
        }

        [Test]
        public async Task Should_TradeNegotiateAndTalk_When_TwoPlayersMeet()
        {
            OnlineGameSession seller = await ConnectAsync("Satıcı");
            OnlineGameSession buyer = await ConnectAsync("Alıcı");
            var sellerNews = new List<SocialNotice>();
            var buyerNews = new List<SocialNotice>();
            seller.SocialRaised += sellerNews.Add;
            buyer.SocialRaised += buyerNews.Add;
            Assert.That(seller.Current.Balance, Is.EqualTo(100m));
            Assert.That(seller.Current.Products, Is.Not.Empty);
            Assert.That(seller.Current.Orders, Is.Not.Empty, "gün başlamadı");

            decimal price = Math.Round(seller.Current.FindProduct("elma")!.CurrentPrice, 2);
            Succeed(await seller.CreateListingAsync("elma", 4, price));
            string listingId = seller.Current.Listings.Single(listing => listing.IsMine).Id;
            await buyer.RefreshAsync();
            string sellerId = buyer.Online.SellerIds[listingId];
            Succeed(await buyer.ToggleFollowAsync(sellerId));
            Succeed(await buyer.BuyAsync(listingId, 1));
            Assert.That(buyer.Current.GetQuantity("elma"), Is.EqualTo(6));

            Succeed(await buyer.CommentAsync(listingId, "Son fiyat?"));
            await seller.RefreshAsync();
            CommentView question = seller.Current.Comments.Single(comment => comment.ListingId == listingId);
            Assert.That(question.IsMine, Is.False);
            Succeed(await seller.CommentAsync(listingId, "Biraz inerim", question.Id));

            decimal offerPrice = Math.Round(price * 0.9m, 2);
            Assert.That((await buyer.MakeOfferAsync(listingId, 1, price)).Message, Does.Contain("arasında olmalı"));
            Succeed(await buyer.MakeOfferAsync(listingId, 2, offerPrice));
            await seller.RefreshAsync();
            OfferView offer = seller.Current.Offers.Single();
            Assert.That((offer.BuyerName, offer.HoursLeft, offer.IsMine), Is.EqualTo((buyer.Current.PlayerName, 24, false)));
            decimal before = seller.Current.Balance;
            Succeed(await seller.AnswerOfferAsync(offer.Id, true));
            Assert.That(seller.Current.Balance, Is.EqualTo(before + (2 * offerPrice)));

            await buyer.RefreshAsync();
            Assert.That(buyer.Current.GetQuantity("elma"), Is.EqualTo(8));
            Assert.That(sellerNews.Select(notice => notice.Kind), Is.EqualTo(new[] { SocialNoticeKind.CommentReceived, SocialNoticeKind.OfferReceived }));
            Assert.That(buyerNews.Select(notice => notice.Kind), Is.EqualTo(new[] { SocialNoticeKind.CommentReceived, SocialNoticeKind.OfferAccepted }));

            Succeed(await seller.CancelListingAsync(listingId));
            Succeed(await seller.DeleteAccountAsync());
            await buyer.RefreshAsync();
            Assert.That(buyer.Current.Traders.Any(trader => trader.Id == sellerId), Is.False);
        }

        [Test]
        public async Task Should_WithdrawReportAndBlock_When_PlayerWantsOut()
        {
            OnlineGameSession seller = await ConnectAsync("Tezgâh");
            OnlineGameSession buyer = await ConnectAsync("Müşteri");
            decimal price = Math.Round(seller.Current.FindProduct("ekmek")!.CurrentPrice, 2);
            Succeed(await seller.CreateListingAsync("ekmek", 2, price));
            string listingId = seller.Current.Listings.Single(listing => listing.IsMine).Id;
            await buyer.RefreshAsync();
            Succeed(await buyer.MakeOfferAsync(listingId, 1, Math.Round(price * 0.85m, 2)));
            Succeed(await buyer.WithdrawOfferAsync(buyer.Current.Offers.Single().Id));
            Assert.That(buyer.Current.Offers, Is.Empty);

            Succeed(await buyer.CommentAsync(listingId, "Kötü söz"));
            await seller.RefreshAsync();
            string commentId = seller.Current.Comments.Single(comment => comment.ListingId == listingId).Id;
            Succeed(await seller.ReportCommentAsync(commentId));
            Succeed(await seller.SetBlockedAsync(seller.Online.AuthorIds[commentId], true));
            Assert.That(seller.Current.Comments.Any(comment => comment.ListingId == listingId), Is.False);
            Assert.That((await buyer.CommentAsync(listingId, "Yine ben")).Message, Is.EqualTo("Bu tüccar seninle ticaret yapmak istemiyor."));
        }

        [Test]
        public async Task Should_PayForRealMovesOnly_When_SideGameEnds()
        {
            OnlineGameSession session = await ConnectAsync("Oyuncu");
            ulong seed = session.Current.SideGame.Seed;
            List<IReadOnlyList<int>> moves = Play(new LinkGame(seed), new Random(1));

            Assert.That((await session.FinishSideGameAsync(moves.Take(moves.Count - 1).ToList())).Message, Does.Contain("yarım kalmış"));
            Assert.That(session.Current.SideGame.Seed, Is.EqualTo(seed), "yarım el yeni tahta vermemeli");
            decimal before = session.Current.Balance;
            Succeed(await session.FinishSideGameAsync(moves));
            Assert.That(session.Current.Balance, Is.GreaterThan(before));
            Assert.That(session.Current.SideGame.Seed, Is.Not.EqualTo(seed));
            Assert.That((await session.FinishSideGameAsync(moves)).IsSuccess, Is.False, "aynı el iki kez ödendi");
        }

        /// <summary>Kural iki dilde yazılı; biri değişirse dürüst oyuncunun ödülü reddedilir.</summary>
        [Test]
        public async Task Should_ScoreLikeTheGame_When_ServerReplaysMoves()
        {
            const int GameCount = 150;
            var random = new Random(20261229);
            using var handler = new LocalSupabase();
            for (int index = 0; index < GameCount; index++)
            {
                ulong seed = ((ulong)random.NextInt64() << 1) ^ (ulong)index;
                var game = new LinkGame(seed);
                List<IReadOnlyList<int>> moves = Play(game, random);
                string reply = await handler.CallAsync("test_replay", new { p_seed = seed.ToString(), p_moves = moves });
                decimal performance = JsonConvert.DeserializeObject<decimal>(reply);
                Assert.That(performance, Is.EqualTo(game.Performance).Within(0.0000001m), $"tohum {seed}");
            }
        }

        /// <summary>Kısa, uzun ve sandıklı zincirleri karışık oynar.</summary>
        private static List<IReadOnlyList<int>> Play(LinkGame game, Random random)
        {
            var moves = new List<IReadOnlyList<int>>();
            while (!game.IsFinished)
            {
                List<int> chain = game.FindMove()!.ToList();
                int wanted = random.Next(LinkGame.MIN_CHAIN, 10);
                while (chain.Count < wanted)
                {
                    int next = Enumerable.Range(0, game.Board.Count).OrderBy(_ => random.Next())
                        .Cast<int?>().FirstOrDefault(cell => game.CanExtend(chain, cell!.Value)) ?? -1;
                    if (next < 0)
                    {
                        break;
                    }

                    chain.Add(next);
                }

                Assert.That(game.TryPlay(chain), Is.True);
                moves.Add(chain);
            }

            return moves;
        }

        private static void Succeed(ActionResult result) => Assert.That(result.IsSuccess, Is.True, result.Message);

        private async Task<OnlineGameSession> ConnectAsync(string name)
        {
            var client = new SupabaseClient(FakeServer.Config, new MemoryStore(), new LocalSupabase());
            ConnectResult result = await OnlineGameSession.ConnectAsync(client, $"{name} {Guid.NewGuid().ToString("N")[..6]}");
            Assert.That(result.Session, Is.Not.Null, result.Message);
            sessions.Add(result.Session!);
            return result.Session!;
        }
    }
}

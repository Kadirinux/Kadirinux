using System;
using System.Linq;
using NUnit.Framework;
using Yawa.Feed.Core;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    public sealed class InboxTests
    {
        private const string SELLER = "Demir";

        [Test]
        public void Offer_AppearsOnce_AndWaits()
        {
            var inbox = new Inbox();
            GameSnapshot market = CreateMarket(new[] { CreateOffer("o1", 8m) });

            inbox.Update(market);
            inbox.Update(market);

            InboxMessage message = inbox.State.Messages.Single();
            Assert.That(message.Person, Is.EqualTo(SELLER));
            Assert.That(message.State, Is.EqualTo(DealState.Waiting));
            Assert.That(inbox.AwaitsReply(SELLER), Is.True);
        }

        [Test]
        public void IncomingOffer_IsListedUnderBuyer_AndCountsAsUnread()
        {
            var inbox = new Inbox();
            inbox.Update(CreateMarket(new[] { new OfferView("o1", "l1", "elma", "Kaya", "Ömer", 1, 9m, false, 5) }));

            Assert.That(inbox.State.Messages.Single().Person, Is.EqualTo("Kaya"));
            Assert.That(inbox.UnreadMessages, Is.EqualTo(1));
            inbox.MarkRead("Kaya");
            Assert.That(inbox.UnreadMessages, Is.Zero);
        }

        [TestCase(SocialNoticeKind.OfferAccepted, DealState.Accepted)]
        [TestCase(SocialNoticeKind.OfferRejected, DealState.Rejected)]
        public void Answer_IsKept_AfterTheMarketDropsTheOffer(SocialNoticeKind kind, DealState expected)
        {
            var inbox = new Inbox();
            inbox.Update(CreateMarket(new[] { CreateOffer("o1", 8m) }));
            inbox.Update(CreateMarket(Array.Empty<OfferView>()));

            inbox.Note(new SocialNotice(kind, "", "elma", SELLER, 16m));

            Assert.That(inbox.State.Messages[0].State, Is.EqualTo(expected));
            Assert.That(inbox.State.Messages.Last().IsMine, Is.False);
        }

        [Test]
        public void Answer_FindsTheOfferWithTheSameAmount()
        {
            var inbox = new Inbox();
            inbox.Update(CreateMarket(new[] { CreateOffer("o1", 8m), CreateOffer("o2", 9m) }));

            inbox.Note(new SocialNotice(SocialNoticeKind.OfferAccepted, "", "elma", SELLER, 16m));

            Assert.That(inbox.State.Messages[0].State, Is.EqualTo(DealState.Accepted));
            Assert.That(inbox.State.Messages[1].State, Is.EqualTo(DealState.Waiting));
        }

        [Test]
        public void Offer_ThatVanishesWithoutAnswer_IsClosed()
        {
            var inbox = new Inbox();
            inbox.Update(CreateMarket(new[] { CreateOffer("o1", 8m) }));
            inbox.Update(CreateMarket(Array.Empty<OfferView>()));

            Assert.That(inbox.State.Messages.Single().State, Is.EqualTo(DealState.Closed));
        }

        [Test]
        public void Question_GetsItsReplyInChat_AndStaysOutOfComments()
        {
            var inbox = new Inbox();
            inbox.AddQuestion(SELLER, "c1", "Son fiyatın ne olur?");
            var question = new CommentView("c1", "l1", "Ömer", "Son fiyatın ne olur?", "", true);
            var reply = new CommentView("c2", "l1", SELLER, "Son fiyatım 8 Yawa.", "c1", false);
            var open = new CommentView("c3", "l1", "Kaya", "Fiyatı makul görünüyor.", "", false);

            GameSnapshot market = CreateMarket(Array.Empty<OfferView>(), question, reply, open);
            inbox.Update(market);
            inbox.Update(market);

            Assert.That(inbox.State.Messages.Select(message => message.Text), Is.EqualTo(new[] { question.Text, reply.Text }));
            Assert.That(inbox.IsPrivate(question) && inbox.IsPrivate(reply), Is.True);
            Assert.That(inbox.IsPrivate(open), Is.False);
            Assert.That(inbox.AwaitsReply(SELLER), Is.False);
        }

        [Test]
        public void Activities_AreNewestFirst_AndLimited()
        {
            var inbox = new Inbox();
            for (int i = 0; i < 100; i++)
            {
                inbox.AddActivity("SoldWithProfit", i.ToString(), "", "elma");
            }

            Assert.That(inbox.State.Activities[0].Text, Is.EqualTo("99"));
            Assert.That(inbox.State.Activities.Count, Is.LessThan(100));
            inbox.MarkActivitiesRead();
            Assert.That(inbox.UnreadActivities, Is.Zero);
        }

        private static OfferView CreateOffer(string id, decimal unitPrice) => new OfferView(id, "l1", "elma", "Ömer", SELLER, 2, unitPrice, true, 5);

        // Sohbet yalnızca teklif ve yorumlara bakar; geri kalanı boş bırakılır.
        private static GameSnapshot CreateMarket(OfferView[] offers, params CommentView[] comments) => new GameSnapshot(
            "Ömer",
            100m,
            100m,
            null!,
            null!,
            Array.Empty<ProductView>(),
            Array.Empty<ListingView>(),
            Array.Empty<InventoryView>(),
            Array.Empty<OrderView>(),
            Array.Empty<TraderView>(),
            Array.Empty<NewsView>(),
            offers,
            comments,
            null!);
    }
}

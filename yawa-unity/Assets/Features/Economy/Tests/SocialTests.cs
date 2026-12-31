#nullable enable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    public sealed class SocialTests
    {
        private const string SELLER = "seller";
        private const string BUYER = "buyer";
        private EconomyEngine engine = null!;
        private string listingId = "";

        [SetUp]
        public void SetUp()
        {
            engine = new EconomyEngine(new EconomyConfig(), 42UL);
            engine.AddTrader(SELLER, "Satıcı");
            engine.AddTrader(BUYER, "Alıcı");
            listingId = engine.CreateListing(SELLER, ProductIds.APPLE, 4, 120m).CreatedId!;
            engine.DrainEvents();
        }

        [Test]
        public void should_tellSeller_when_offerIsMade()
        {
            CommandResult result = engine.MakeOffer(BUYER, listingId, 2, 100m);

            EconomyEvent received = engine.DrainEvents().Single();
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(received.Type, Is.EqualTo(EconomyEventType.OfferReceived));
            Assert.That(received.TraderId, Is.EqualTo(SELLER));
            Assert.That(received.SubjectId, Is.EqualTo(result.CreatedId));
            Assert.That(Buyer.Balance, Is.EqualTo(1000m), "Para kabul anında çekilir.");
        }

        [Test]
        public void should_tradeAtOfferedPrice_when_sellerAccepts()
        {
            decimal sellerBefore = Seller.Balance;
            string offerId = engine.MakeOffer(BUYER, listingId, 2, 100m).CreatedId!;

            CommandResult result = engine.AcceptOffer(SELLER, offerId);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(Buyer.Balance, Is.EqualTo(800m));
            Assert.That(Seller.Balance, Is.EqualTo(sellerBefore + 200m));
            Assert.That(Buyer.Inventory[ProductIds.APPLE].Quantity, Is.EqualTo(7));
            Assert.That(engine.FindListing(listingId)!.Quantity, Is.EqualTo(2));
            Assert.That(engine.State.Offers, Is.Empty);
        }

        [TestCase(59)]
        [TestCase(120)]
        [TestCase(100.5)]
        [TestCase(-10)]
        public void should_rejectOffer_when_priceIsOutOfRange(double price) =>
            AssertError(engine.MakeOffer(BUYER, listingId, 1, (decimal)price), EconomyError.InvalidPrice);

        [Test]
        public void should_rejectOffer_when_ruleIsBroken()
        {
            AssertError(engine.MakeOffer(SELLER, listingId, 1, 100m), EconomyError.OwnListing);
            AssertError(engine.MakeOffer(BUYER, listingId, 5, 100m), EconomyError.InvalidQuantity);
            AssertError(engine.MakeOffer(BUYER, listingId, 0, 100m), EconomyError.InvalidQuantity);
            AssertError(engine.MakeOffer(BUYER, "yok", 1, 100m), EconomyError.ListingNotFound);
            engine.MakeOffer(BUYER, listingId, 1, 100m);
            AssertError(engine.MakeOffer(BUYER, listingId, 1, 110m), EconomyError.OfferAlreadyMade);
        }

        [Test]
        public void should_protectOffer_when_strangerAnswers()
        {
            string offerId = engine.MakeOffer(BUYER, listingId, 1, 100m).CreatedId!;

            AssertError(engine.AcceptOffer(BUYER, offerId), EconomyError.NotOwner);
            AssertError(engine.RejectOffer(BUYER, offerId), EconomyError.NotOwner);
            AssertError(engine.WithdrawOffer(SELLER, offerId), EconomyError.NotOwner);
            Assert.That(engine.FindOffer(offerId), Is.Not.Null);
        }

        [Test]
        public void should_keepGoodsWithSeller_when_buyerSpentTheMoney()
        {
            string offerId = engine.MakeOffer(BUYER, listingId, 4, 110m).CreatedId!;
            Buyer.Balance = 1m;

            AssertError(engine.AcceptOffer(SELLER, offerId), EconomyError.BuyerCannotPay);

            Assert.That(Buyer.Balance, Is.EqualTo(1m));
            Assert.That(engine.FindListing(listingId)!.Quantity, Is.EqualTo(4));
            Assert.That(engine.State.Offers, Is.Empty);
        }

        [Test]
        public void should_closeOfferAndComments_when_listingIsCancelled()
        {
            engine.MakeOffer(BUYER, listingId, 1, 100m);
            engine.AddComment(BUYER, listingId, "Taze mi?");
            engine.DrainEvents();

            engine.CancelListing(SELLER, listingId);

            Assert.That(engine.State.Offers, Is.Empty);
            Assert.That(engine.State.Comments, Is.Empty);
            Assert.That(engine.DrainEvents().Select(item => item.Type), Does.Contain(EconomyEventType.OfferClosed));
        }

        [Test]
        public void should_shrinkOffer_when_partOfListingIsSold()
        {
            string offerId = engine.MakeOffer(BUYER, listingId, 4, 100m).CreatedId!;

            engine.BuyListing(BUYER, listingId, 3);

            Assert.That(engine.FindOffer(offerId)!.Quantity, Is.EqualTo(1));
        }

        [Test]
        public void should_expireOffer_when_dayPassesWithoutAnswer()
        {
            // Müşteriler ilanı bitirip teklifi erken düşürmesin.
            engine.FindProduct(ProductIds.APPLE)!.DailyCustomers = 0m;
            engine.MakeOffer(BUYER, listingId, 1, 100m);
            for (int hour = 0; hour < engine.Config.OfferLifetimeHours; hour++)
            {
                Assert.That(engine.State.Offers, Has.Count.EqualTo(1));
                engine.AdvanceHour();
            }

            Assert.That(engine.State.Offers, Is.Empty);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("<b>kalın</b>")]
        [TestCase("satır\nsonu")]
        public void should_rejectComment_when_textIsInvalid(string text) =>
            AssertError(engine.AddComment(BUYER, listingId, text), EconomyError.InvalidComment);

        [Test]
        public void should_limitVisitorButNotSeller_when_manyCommentsAreWritten()
        {
            List<string> questionIds = Enumerable.Range(0, engine.Config.MaxCommentsPerListing)
                .Select(index => engine.AddComment(BUYER, listingId, $"Soru {index}").CreatedId!)
                .ToList();

            AssertError(engine.AddComment(BUYER, listingId, "Bir soru daha"), EconomyError.TooManyComments);
            Assert.That(engine.AddComment(BUYER, listingId, new string('a', 141)).Error, Is.EqualTo(EconomyError.InvalidComment));
            foreach (string questionId in questionIds.Append(questionIds[0]))
            {
                Assert.That(engine.AddComment(SELLER, listingId, "Evet", questionId).IsSuccess, Is.True);
            }
        }

        [Test]
        public void should_followOnce_when_calledTwice()
        {
            engine.Follow(BUYER, SELLER);
            engine.Follow(BUYER, SELLER);

            Assert.That(engine.State.Follows, Has.Count.EqualTo(1));
            Assert.That(engine.Follow(BUYER, BUYER).IsSuccess, Is.False);
            engine.Unfollow(BUYER, SELLER);
            Assert.That(engine.IsFollowing(BUYER, SELLER), Is.False);
        }

        [Test]
        public void should_countShelvesAndCustomers_when_marketIsMeasured()
        {
            ProductState apple = engine.FindProduct(ProductIds.APPLE)!;

            Assert.That(engine.GetMarketSupply(ProductIds.APPLE), Is.EqualTo(4));
            Assert.That(engine.GetDailyDemand(apple), Is.EqualTo(24), "Tüccar başına 12 müşteri, iki tüccar.");
        }

        [Test]
        public void should_stopPaying_when_sideGameLimitIsReached()
        {
            decimal earned = Enumerable.Range(0, 10).Sum(_ => engine.RewardSideGame(BUYER, 1m).Amount);

            // Kazanç varlığı, varlık da sınırı kıl payı büyütür; bu yüzden son sınır ölçülür.
            decimal limit = engine.GetSideGameDailyLimit(Buyer);

            Assert.That(earned, Is.LessThanOrEqualTo(limit));
            Assert.That(earned, Is.GreaterThan(limit * 0.9m));
            Assert.That(engine.State.Traders.Sum(trader => trader.Balance), Is.EqualTo(engine.State.MoneyFlows.Values.Sum()));
        }

        [TestCase(-5, 0)]
        [TestCase(0, 0)]
        [TestCase(50, 1)]
        public void should_clampPerformance_when_rewardingSideGame(double performance, double expected)
        {
            decimal fullReward = Money.Round(engine.GetSideGameDailyLimit(Buyer) / engine.Config.SideGamePlaysPerDay);

            Assert.That(engine.RewardSideGame(BUYER, (decimal)performance).Amount, Is.EqualTo(fullReward * (decimal)expected));
        }

        [Test]
        public void should_honorSpokenPrice_when_playerAsksBotAndOffersIt()
        {
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Kadir", 5UL);
            BotPersonality personality = BotRoster.Default[0];
            var bot = new BotTrader(world.Engine, personality, new DeterministicRandom(1UL));
            Listing listing = world.Engine.FindListing(
                world.Engine.CreateListing(personality.TraderId, ProductIds.APPLE, 2, 130m).CreatedId!)!;

            world.Engine.AddComment(SinglePlayerWorld.PLAYER_ID, listing.Id, "Son fiyatın ne?");
            bot.Answer();
            decimal lowestPrice = bot.GetLowestPrice(listing);
            world.Engine.MakeOffer(SinglePlayerWorld.PLAYER_ID, listing.Id, 1, lowestPrice);
            bot.Answer();

            Assert.That(
                world.Engine.State.Comments.Last().Text,
                Is.EqualTo(SocialPhrases.DescribeLowestPrice(lowestPrice)));
            Assert.That(world.Player.Inventory[ProductIds.APPLE].Quantity, Is.EqualTo(6));
        }

        [Test]
        public void should_rejectLowOffer_when_botWouldLoseMoney()
        {
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Kadir", 5UL);
            BotPersonality personality = BotRoster.Default[0];
            var bot = new BotTrader(world.Engine, personality, new DeterministicRandom(1UL));
            string id = world.Engine.CreateListing(personality.TraderId, ProductIds.APPLE, 2, 130m).CreatedId!;
            world.Engine.MakeOffer(SinglePlayerWorld.PLAYER_ID, id, 1, 70m);
            world.Engine.DrainEvents();

            bot.Answer();

            Assert.That(world.Engine.DrainEvents().Single().Type, Is.EqualTo(EconomyEventType.OfferRejected));
        }

        [Test]
        public void should_receiveOffersAndComments_when_playerKeepsShelfFull()
        {
            SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Kadir", 3UL);
            int offers = 0;
            int comments = 0;
            for (int hour = 0; hour < 5 * 24; hour++)
            {
                if (world.Engine.State.Listings.All(listing => listing.SellerId != SinglePlayerWorld.PLAYER_ID))
                {
                    world.Engine.BuyFromWholesaler(SinglePlayerWorld.PLAYER_ID, ProductIds.APPLE, 5);
                    world.Engine.CreateListing(SinglePlayerWorld.PLAYER_ID, ProductIds.APPLE, 5, Money.Round(world.Engine.FindProduct(ProductIds.APPLE)!.CurrentPrice * 1.1m));
                }

                world.AdvanceHour();
                IEnumerable<EconomyEvent> mine = world.Engine.DrainEvents().Where(item => item.TraderId == SinglePlayerWorld.PLAYER_ID).ToList();
                offers += mine.Count(item => item.Type == EconomyEventType.OfferReceived);
                comments += mine.Count(item => item.Type == EconomyEventType.CommentReceived);
            }

            TestContext.WriteLine($"Beş günde {offers} teklif, {comments} yorum");
            Assert.That(offers, Is.InRange(2, 40));
            Assert.That(comments, Is.InRange(1, 40));
        }

        private Trader Seller => engine.FindTrader(SELLER)!;

        private Trader Buyer => engine.FindTrader(BUYER)!;

        private static void AssertError(CommandResult result, EconomyError expected) =>
            Assert.That(result.Error, Is.EqualTo(expected));
    }
}

using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Yawa.Sample;
using Yawa.Shared.Art;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    public sealed class SampleGameSessionTests
    {
        private static readonly DateTimeOffset MidSeason = new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

        private SampleGameSession session = null!;
        private int changeCount;

        [SetUp]
        public void SetUp()
        {
            session = new SampleGameSession("Tüccar", MidSeason);
            changeCount = 0;
            session.Changed += () => changeCount++;
        }

        [Test]
        public async Task Buy_MovesMoneyAndItem()
        {
            ListingView listing = session.Current.Listings.First(item => item.ProductId == "elma");

            ActionResult result = await session.BuyAsync(listing.Id);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(session.Current.Balance, Is.EqualTo(100m - listing.Price));
            Assert.That(session.Current.GetQuantity("elma"), Is.EqualTo(6));
            Assert.That(session.Current.Listings.Any(item => item.Id == listing.Id), Is.False);
            Assert.That(changeCount, Is.EqualTo(1));
        }

        [Test]
        public async Task Buy_RejectsUnaffordableAndSoldListings()
        {
            ListingView expensive = session.Current.Listings.First(item => item.ProductId == "altin");

            Assert.That((await session.BuyAsync(expensive.Id)).IsSuccess, Is.False);
            Assert.That((await session.BuyAsync("yok")).IsSuccess, Is.False);
            Assert.That(session.Current.Balance, Is.EqualTo(100m));
            Assert.That(changeCount, Is.Zero);
        }

        [Test]
        public async Task CreateListing_ChargesFeeAndCannotBuyOwn()
        {
            ActionResult result = await session.CreateListingAsync("elma", 15m);
            ListingView mine = session.Current.Listings.Single(item => item.IsMine);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(session.Current.Balance, Is.EqualTo(98m));
            Assert.That(session.Current.GetQuantity("elma"), Is.EqualTo(4));
            Assert.That((await session.BuyAsync(mine.Id)).IsSuccess, Is.False);
        }

        [Test]
        public async Task CreateListing_RejectsNonPositivePriceAndMissingItem()
        {
            Assert.That((await session.CreateListingAsync("elma", 0m)).IsSuccess, Is.False);
            Assert.That((await session.CreateListingAsync("elma", -5m)).IsSuccess, Is.False);
            Assert.That((await session.CreateListingAsync("araba", 5m)).IsSuccess, Is.False);
        }

        [Test]
        public async Task CreateBrand_RequiresBalance()
        {
            BrandRequest.TryCreate("Kaya", "Kalem", 5m, out BrandRequest? request, out _);

            Assert.That((await session.CreateBrandAsync(request!)).IsSuccess, Is.False);
        }

        [Test]
        public async Task ToggleFollow_SwitchesStateAndRejectsSelf()
        {
            await session.ToggleFollowAsync("kaya");
            Assert.That(session.Current.Traders.Single(item => item.Id == "kaya").IsFollowed, Is.True);

            await session.ToggleFollowAsync("kaya");
            Assert.That(session.Current.Traders.Single(item => item.Id == "kaya").IsFollowed, Is.False);
            Assert.That((await session.ToggleFollowAsync("me")).IsSuccess, Is.False);
        }

        [Test]
        public void Tick_UpdatesClockWithoutRebuildingScreens()
        {
            TimeSpan before = session.Current.Season.Remaining;

            session.Tick(MidSeason.AddSeconds(1));

            Assert.That(session.Current.Season.Remaining, Is.EqualTo(before - TimeSpan.FromSeconds(1)));
            Assert.That(changeCount, Is.Zero);
        }

        [Test]
        public void Tick_AnnouncesShowcaseOpening()
        {
            session.Tick(new DateTimeOffset(2027, 1, 29, 0, 0, 0, TimeSpan.Zero));

            Assert.That(session.Current.Season.IsShowcaseOpen, Is.True);
            Assert.That(changeCount, Is.EqualTo(1));
        }

        [Test]
        public void EveryProduct_HasItsOwnDrawing() =>
            Assert.That(session.Current.Products.Select(product => product.Id), Is.EquivalentTo(ProductArt.KnownProductIds));
    }
}

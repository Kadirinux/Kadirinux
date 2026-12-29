using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yawa.Town.Core;

namespace Yawa.Tests.EditMode
{
    public sealed class TownCrowdTests
    {
        private const float PHONE_ASPECT = 844f / 390f;

        [Test]
        public void SetMarket_ShowsMoreCratesAndShorterQueue_WhenSupplyIsHigh()
        {
            (int scarceCrates, int scarceQueue) = CountAround(supply: 5, demand: 50);
            (int plentyCrates, int plentyQueue) = CountAround(supply: 100, demand: 50);

            Assert.That(plentyCrates, Is.GreaterThan(scarceCrates));
            Assert.That(plentyQueue, Is.LessThan(scarceQueue));
        }

        [Test]
        public void SetMarket_ShowsNoCrate_WhenStallsAreEmpty()
        {
            Assert.That(CountAround(supply: 0, demand: 0).Crates, Is.Zero);
        }

        [Test]
        public void SetMarket_IgnoresCollectibles()
        {
            Assert.That(() => new TownCrowd().SetMarket("altin_tac", 1, 1), Throws.Nothing);
        }

        [Test]
        public void SendShopper_ComesAndLeaves()
        {
            var crowd = new TownCrowd();
            int before = CountPeople(crowd);
            crowd.SendShopper(1);
            crowd.SendShopper(99);
            crowd.Advance(1f);
            Assert.That(CountPeople(crowd), Is.EqualTo(before + 2));

            crowd.Advance(5f);
            Assert.That(CountPeople(crowd), Is.EqualTo(before));
        }

        [Test]
        public void SetPodium_DressesPlayerInTheirOwnColor()
        {
            var crowd = new TownCrowd();
            crowd.SetPodium(new List<bool> { false, true, false, false });
            crowd.Advance(0.1f);

            TownOutfit[] podium = crowd.Outfits.Skip(crowd.Outfits.Count - TownCrowd.PODIUM_SIZE).ToArray();
            Assert.That(podium.Select(outfit => outfit.Coat == TownPalette.PLAYER_COAT), Is.EqualTo(new[] { false, true, false }));
            Assert.That(crowd.People.Skip(crowd.People.Count - TownCrowd.PODIUM_SIZE).All(pose => pose.IsVisible), Is.True);
        }

        [Test]
        public void Walkers_StayInTown()
        {
            var crowd = new TownCrowd();
            for (int i = 0; i < 2000; i++)
            {
                crowd.Advance(0.1f);
                Assert.That(crowd.People.All(pose => Math.Abs(pose.Position.X - TownLayout.MIDDLE) < 40f && Math.Abs(pose.Position.Z - TownLayout.MIDDLE) < 40f), Is.True);
            }
        }

        [Test]
        public void Frame_KeepsFocusBetweenBars_AndFitsNarrowSpace()
        {
            TownFrame open = TownFrame.For(TownLayout.SHOP, PHONE_ASPECT, 0.1f, 0.1f);
            TownFrame covered = TownFrame.For(TownLayout.SHOP, PHONE_ASPECT, 0.1f, 0.6f);

            Assert.That(open.Lift, Is.EqualTo(0f).Within(0.001f));
            Assert.That(covered.Lift, Is.LessThan(0f), "Alt pencere büyüyünce dükkân yukarı kaymalı.");
            Assert.That(TownFrame.For(TownFrame.MARKET, PHONE_ASPECT, 0.1f, 0.6f).Width, Is.GreaterThan(TownFrame.For(TownFrame.MARKET, PHONE_ASPECT, 0.1f, 0.1f).Width));
        }

        [Test]
        public void Frame_RejectsUnknownViewAndEmptyScreen()
        {
            Assert.That(() => TownFrame.For("yok", PHONE_ASPECT, 0f, 0f), Throws.ArgumentException);
            Assert.That(() => TownFrame.For(TownFrame.MARKET, 0f, 0f, 0f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        private static (int Crates, int Queue) CountAround(int supply, int demand)
        {
            var crowd = new TownCrowd();
            int before = CountPeople(crowd);
            crowd.SetMarket("elma", supply, demand);
            crowd.Advance(0f);
            return (crowd.Crates.Count(pose => pose.IsVisible), CountPeople(crowd) - before);
        }

        private static int CountPeople(TownCrowd crowd) => crowd.People.Count(pose => pose.IsVisible);
    }
}

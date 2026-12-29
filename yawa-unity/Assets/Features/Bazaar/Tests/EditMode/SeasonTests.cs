using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yawa.Bazaar.Core;

namespace Yawa.Bazaar.Tests
{
    public sealed class SeasonTests
    {
        private const float Frame = 1f / 60f;

        private static Season StartSelling(uint seed = 7, StreetId street = StreetId.Neighbourhood)
        {
            var season = new Season(street == StreetId.Neighbourhood ? 1 : 2, seed, Array.Empty<TreasureId>());
            Assert.That(season.ChooseStreet(street), Is.True);
            season.Buy(0);
            season.Buy(1);
            Assert.That(season.OpenStall(), Is.True);
            return season;
        }

        private static void HoldUntil(Season season, float tension)
        {
            while (season.Haggle!.Tension < tension)
            {
                season.Haggle.Hold(Frame);
            }
        }

        [Test]
        public void Release_JustBelowLimit_IsPerfectAndPays()
        {
            Season season = StartSelling();
            int money = season.Money;
            season.Offer(0);
            HoldUntil(season, 0.94f);

            Sale sale = season.Release();

            Assert.That(sale.Result, Is.EqualTo(HaggleResult.Perfect));
            Assert.That(season.Money, Is.EqualTo(money + sale.Price));
            Assert.That(season.Stall.Count, Is.EqualTo(1));
        }

        [Test]
        public void Release_AboveLimit_CostsTeaThenCustomerLeaves()
        {
            Season season = StartSelling();
            season.Offer(0);
            int tea = season.Haggle!.Tea, money = season.Money;
            for (int left = tea; left > 0; left--)
            {
                HoldUntil(season, 1.4f);
                Assert.That(season.Release().Result, Is.EqualTo(left > 1 ? HaggleResult.Refused : HaggleResult.WalkedAway));
            }

            Assert.That(season.Money, Is.EqualTo(money));
            Assert.That(season.Stall.Count, Is.EqualTo(2), "Müşteri kalkınca mal tezgâhta kalmalı.");
        }

        [Test]
        public void TakeBack_KeepsSpentTea()
        {
            Season season = StartSelling();
            season.Offer(0);
            int tea = season.Haggle!.Tea;
            HoldUntil(season, 1.4f);
            season.Release();
            season.TakeBack();
            season.Offer(1);

            Assert.That(season.Haggle!.Tea, Is.EqualTo(tea - 1));
        }

        [Test]
        public void ReturnGood_GivesBackSameMoney()
        {
            var season = new Season(1, 3, Array.Empty<TreasureId>());
            season.ChooseStreet(StreetId.Neighbourhood);
            int money = season.Money;
            season.Buy(1);
            season.ReturnGood(0);

            Assert.That(season.Money, Is.EqualTo(money));
            Assert.That(season.Stall, Is.Empty);
        }

        [Test]
        public void Thief_WhenMissed_TakesOneGood_WhenCaught_LeavesTip()
        {
            foreach (bool isCaught in new[] { true, false })
            {
                Season season = Enumerable.Range(1, 200).Select(seed => StartSelling((uint)seed, StreetId.Harbour))
                    .First(candidate =>
                    {
                        candidate.CallNext();
                        return candidate.IsThiefHere;
                    });
                int goods = season.Stall.Count, money = season.Money;

                int tip = season.ResolveThief(isCaught);

                Assert.That(season.Stall.Count, Is.EqualTo(isCaught ? goods : goods - 1));
                Assert.That(season.Money, Is.EqualTo(money + tip));
                Assert.That(tip > 0, Is.EqualTo(isCaught));
                Assert.That(season.IsThiefHere, Is.False);
            }
        }

        [Test]
        public void Treasure_WhenBought_StaysInAlbum()
        {
            var season = new Season(2, 11, new[] { TreasureId.Saz });
            season.ChooseStreet(StreetId.Antiques);
            season.Buy(0);
            season.OpenStall();
            while (season.Phase == SeasonPhase.Selling && season.Current?.IsSeller != true)
            {
                season.CallNext();
            }

            Assert.That(season.AskForTreasure(), Is.True);
            float limit = season.Haggle!.Limit;
            if (limit > season.Money)
            {
                HoldUntil(season, 0.95f);
                Assert.That(season.Release().Result, Is.EqualTo(HaggleResult.Refused), "Parası yetmeyen alamaz.");
                return;
            }

            HoldUntil(season, 0.95f);
            season.Release();
            Assert.That(season.Album.Count, Is.EqualTo(2));
        }

        [Test]
        public void Goat_CalmsDownAtRealLimit_WhileDogSweats()
        {
            Assert.That(Temper.Get(CustomerKind.Goat).Read(0.65f).Sweat, Is.GreaterThan(0.9f));
            Assert.That(Temper.Get(CustomerKind.Goat).Read(0.96f).Sweat, Is.LessThan(0.1f));
            Assert.That(Temper.Get(CustomerKind.Dog).Read(0.65f).Sweat, Is.EqualTo(0f));
            Assert.That(Temper.Get(CustomerKind.Dog).Read(0.96f).Sweat, Is.GreaterThan(0.9f));
        }

        [Test]
        public void Profile_RoundTrips_AndSurvivesGarbage()
        {
            Season season = StartSelling();
            var profile = new Profile { SeasonNumber = 3, BestEarned = 900, HasSeenTutorial = true, Unfinished = season.CreateSave() };
            profile.Album.Add(TreasureId.Pearl);
            profile.RecordRace(20000, 410);
            profile.Meet(CustomerKind.Cat);
            profile.Meet(CustomerKind.Cat);

            Profile read = Profile.Read(profile.Write());

            Assert.That(read.Write(), Is.EqualTo(profile.Write()));
            Assert.That(read.Knows(CustomerKind.Cat), Is.True);
            foreach (string broken in new[] { "", "yawa1;x;y;1;;", "yawa1;1;0;1,0,0,0;99;", "yawa1;1;0;1,0,0,0;;;1,99,5,0,0,0,0;5;;" })
            {
                Assert.That(Profile.Read(broken).Unfinished, Is.Null);
            }
        }

        [Test]
        public void Calm_HasNoRentAndNoThief_AndNeverEnds()
        {
            Season season = Season.CreateCalm(5, Array.Empty<TreasureId>());
            for (int day = 0; day < 20; day++)
            {
                Assert.That(season.HasRent || season.IsRentDue, Is.False);
                season.ChooseStreet(season.Day > 1 ? StreetId.Harbour : StreetId.Neighbourhood);
                Stock(season);
                while (season.Phase == SeasonPhase.Selling)
                {
                    Assert.That(season.IsThiefHere, Is.False);
                    season.CallNext();
                }

                season.FinishDay();
                if (season.Phase == SeasonPhase.ChooseCharm) season.ChooseCharm(season.CharmOffers[0]);
            }

            Assert.That(season.Day, Is.EqualTo(21));
        }

        [Test]
        public void Race_IsSameForEveryone_AndLastsOneDay()
        {
            Season first = Season.CreateRace(20450), second = Season.CreateRace(20450);
            foreach (Season race in new[] { first, second })
            {
                race.ChooseStreet(StreetId.Harbour);
                Stock(race);
                while (race.Phase == SeasonPhase.Selling)
                {
                    if (race.IsThiefHere) race.ResolveThief(true);
                    else Sell(race, 0.9f, 0f, new Dice(3));
                }

                race.FinishDay();
                Assert.That(race.Phase, Is.EqualTo(SeasonPhase.Won));
            }

            TestContext.WriteLine($"yarış: oyuncu {first.EarnedToday}, tilki {first.RivalToday}");
            Assert.That(first.EarnedToday, Is.EqualTo(second.EarnedToday).And.GreaterThan(0));
        }

        [Test]
        public void RaceRecord_CountsOnlyForItsDay()
        {
            var profile = new Profile();
            Assert.That(profile.RecordRace(10, 300), Is.True);
            Assert.That(profile.RecordRace(10, 200), Is.False);
            Assert.That(profile.GetRaceBest(11), Is.Zero);
            Assert.That(profile.RecordRace(11, 50), Is.True);
        }

        /// <summary>
        /// Denge: ipuçlarını okuyan oyuncu çoğunlukla kazanmalı, ürkek satan çoğunlukla kaybetmeli.
        /// Yapay oyuncunun isabeti <paramref name="aim"/> çevresinde <paramref name="error"/> kadar dağılır.
        /// </summary>
        [TestCase(0.9f, 0.05f, 0.75, 1.0)]
        [TestCase(0.86f, 0.12f, 0.3, 0.85)]
        [TestCase(0.55f, 0.05f, 0.0, 0.15)]
        public void Balance_RewardsReadingCustomers(float aim, float error, double minWins, double maxWins)
        {
            const int Runs = 300;
            int wins = 0;
            var money = new List<int>[Season.DayCount];
            for (int day = 0; day < money.Length; day++) money[day] = new List<int>();
            for (uint seed = 1; seed <= Runs; seed++)
            {
                Season season = Play(new Season(1, seed * 7919, Array.Empty<TreasureId>()), aim, error, new Dice(seed + 99), money);
                wins += season.Phase == SeasonPhase.Won ? 1 : 0;
            }

            double rate = wins / (double)Runs;
            string curve = string.Join(" ", money.Select(day => day.Count == 0 ? "-" : day.Average().ToString("0")));
            TestContext.WriteLine($"isabet {aim}±{error}: kazanma {rate:P0}, gün sonu kasası {curve}");
            Assert.That(rate, Is.InRange(minWins, maxWins));
        }

        private static Season Play(Season season, float aim, float error, Dice dice, List<int>[] money)
        {
            for (int guard = 0; guard < 2000; guard++)
            {
                switch (season.Phase)
                {
                    case SeasonPhase.ChooseStreet:
                        season.ChooseStreet(season.Day > 1 && dice.Chance(0.5f) ? StreetId.Harbour : StreetId.Neighbourhood);
                        break;
                    case SeasonPhase.Stock:
                        Stock(season);
                        break;
                    case SeasonPhase.Selling when season.IsThiefHere:
                        season.ResolveThief(dice.Chance(0.6f));
                        break;
                    case SeasonPhase.Selling:
                        Sell(season, aim, error, dice);
                        break;
                    case SeasonPhase.DayEnd:
                        money[season.Day - 1].Add(season.Money);
                        season.FinishDay();
                        break;
                    case SeasonPhase.ChooseCharm:
                        season.ChooseCharm(season.CharmOffers[dice.Pick(season.CharmOffers.Count)]);
                        break;
                    default:
                        return season;
                }
            }

            throw new InvalidOperationException("Sezon bitmedi.");
        }

        private static void Stock(Season season)
        {
            for (bool bought = true; bought;)
            {
                bought = false;
                int free = season.SlotCount - season.Stall.Count;
                // Kalan gözleri dolduracak kadar para bırakarak en pahalı malı alır.
                for (int index = season.Supply.Count - 1; index >= 0 && !bought; index--)
                {
                    if (season.Supply[index].Price + ((free - 1) * season.Supply[0].Price) <= season.Money || index == 0)
                    {
                        bought = season.Buy(index);
                    }
                }
            }

            season.OpenStall();
        }

        private static void Sell(Season season, float aim, float error, Dice dice)
        {
            int slot = season.Stall.ToList().FindIndex(item => item.Good == season.Current!.Wish);
            season.Offer(Math.Max(0, slot));
            while (season.Haggle != null)
            {
                float target = aim + dice.Between(-error, error);
                HoldUntil(season, target);
                season.Release();
            }

            season.CallNext();
        }
    }
}

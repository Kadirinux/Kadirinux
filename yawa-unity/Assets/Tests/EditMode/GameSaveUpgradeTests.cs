using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yawa.Economy;
using Yawa.Session;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    /// <summary>Kuruşlu eski kayıt yeni kurallarla açılmalı; oyuncu ne para ne sıra kaybetmeli.</summary>
    public sealed class GameSaveUpgradeTests
    {
        [Test]
        public void OldSave_OpensWithTenTimesTheMoney()
        {
            GameSave save = CreateOldSave();

            EconomyGameSession session = EconomyGameSession.Load(save);

            Assert.That(session.Current.Balance, Is.EqualTo(888m), "88,75 on katına çıkıp yuvarlanır");
            Assert.That(session.Current.FindProduct("ekmek")!.CurrentPrice, Is.EqualTo(21m));
            Assert.That(session.Current.FindProduct("ekmek")!.Supply!.UnitPrice, Is.InRange(16m, 23m));
            Assert.That(session.Current.Listings.Single().UnitPrice, Is.EqualTo(113m));
            Assert.That(session.Current.Inventory.Single(item => item.ProductId == "elma").AverageCost, Is.EqualTo(88m));
            Assert.That(session.CreateSave().Version, Is.EqualTo(GameSave.CurrentVersion));
        }

        [Test]
        public void OldSave_KeepsLedgerBalanced_AndGoesOn()
        {
            EconomyGameSession session = EconomyGameSession.Load(CreateOldSave());
            for (int hour = 0; hour < 72; hour++)
            {
                session.Tick(EconomyGameSession.RealTimePerHour);
            }

            EconomyState state = session.CreateSave().Economy;
            Assert.That(state.Traders.Sum(trader => trader.Balance), Is.EqualTo(state.MoneyFlows.Values.Sum()));
            Assert.That(session.Current.Season.Day, Is.GreaterThan(3));
        }

        [Test]
        public void CurrentSave_IsNotScaledAgain()
        {
            EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", 7UL);
            decimal balance = session.Current.Balance;

            Assert.That(EconomyGameSession.Load(session.CreateSave()).Current.Balance, Is.EqualTo(balance));
        }

        [Test]
        public void OldSave_WithOverfullStorage_KeepsGoodsButBuysNothing()
        {
            GameSave save = CreateOldSave();
            save.Economy.Traders[0].Inventory["ekmek"] = new InventoryItem { Quantity = 300, AverageCost = 1.76m };

            EconomyGameSession session = EconomyGameSession.Load(save);
            ActionResult result = session.RestockAsync("elma", 1).Result;

            Assert.That(session.Current.GetQuantity("ekmek"), Is.EqualTo(300));
            Assert.That(session.Current.Storage.Used, Is.GreaterThan(session.Current.Storage.Capacity));
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Does.StartWith("Deponda yer kalmadı"));
        }

        [TestCase("Son fiyatım 8,5 Yawa.", "Son fiyatım 85 Yawa.")]
        [TestCase("2 Araba için 2.150 Yawa teklif etti.", "2 Araba için 21.500 Yawa teklif etti.")]
        [TestCase("Fiyatı makul görünüyor.", "Fiyatı makul görünüyor.")]
        public void MoneyInOldMessages_IsScaled(string text, string expected) =>
            Assert.That(GameSaveUpgrade.ScaleText(text), Is.EqualTo(expected));

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        public void OnlyKnownVersions_Open(int version, bool expected) =>
            Assert.That(GameSaveUpgrade.CanOpen(new GameSave { Version = version }), Is.EqualTo(expected));

        /// <summary>Sürüm 1 kaydının elle yazılmış küçük bir örneği: yeni alanların hiçbiri yok.</summary>
        private static GameSave CreateOldSave()
        {
            var trader = new Trader { Id = SinglePlayerWorld.PLAYER_ID, Name = "Tüccar", Balance = 88.75m };
            trader.Inventory["elma"] = new InventoryItem { Quantity = 3, AverageCost = 8.8m };
            return new GameSave
            {
                Version = 1,
                Economy = new EconomyState
                {
                    Hour = 60,
                    RandomState = 5UL,
                    Products = new List<ProductState>
                    {
                        CreateProduct("ekmek", "Ekmek", 2m, 2.13m, 30m, 40),
                        CreateProduct("elma", "Elma", 10m, 10.4m, 12m, 16),
                    },
                    Traders = new List<Trader> { trader },
                    Listings = new List<Listing>
                    {
                        new Listing { Id = "listing_1", SellerId = trader.Id, ProductId = "elma", Quantity = 2, UnitPrice = 11.25m, UnitCost = 8.8m, UnitFee = 0.23m, CreatedAtHour = 55 },
                    },
                    MoneyFlows = new Dictionary<MoneyFlow, decimal> { [MoneyFlow.StartingGrant] = 100m, [MoneyFlow.WholesalePurchase] = -11.25m },
                },
            };
        }

        private static ProductState CreateProduct(string id, string name, decimal basePrice, decimal price, decimal customers, int quota) => new ProductState
        {
            Id = id,
            Name = name,
            BasePrice = basePrice,
            CurrentPrice = price,
            DailyCustomers = customers,
            DailyQuota = quota,
            PriceHistory = new List<decimal> { basePrice, price },
        };
    }
}

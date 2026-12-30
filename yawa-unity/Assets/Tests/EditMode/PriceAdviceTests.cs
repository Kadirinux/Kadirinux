using System.Linq;
using NUnit.Framework;
using Yawa.Session;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    public sealed class PriceAdviceTests
    {
        [TestCase(100, 88, 100, TestName = "Suggest_ReturnsMarketPrice_WhenGoodsWereCheap")]
        [TestCase(100, 95, 106.4, TestName = "Suggest_CoversCost_WhenPriceDropped")]
        [TestCase(100, 200, 118, TestName = "Suggest_StaysSellable_WhenCostIsTooHigh")]
        public void Suggest(decimal marketPrice, decimal cost, decimal expected)
        {
            Assert.That(PriceAdvice.Suggest(marketPrice, cost), Is.EqualTo(expected));
        }

        [Test]
        public void NewGame_StartingGoods_AreProfitableAtSuggestedPrice()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", seed);
                foreach (InventoryView item in session.Current.Inventory)
                {
                    decimal market = session.Current.Products.First(product => product.Id == item.ProductId).CurrentPrice;
                    decimal price = PriceAdvice.Suggest(market, item.AverageCost);
                    Assert.That(session.GetListingQuote(item.ProductId, item.Quantity, price).Profit, Is.GreaterThan(0m), $"{item.ProductId}, tohum {seed}");
                }
            }
        }
    }
}

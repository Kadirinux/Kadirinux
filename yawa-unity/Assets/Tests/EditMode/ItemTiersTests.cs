using System.Linq;
using NUnit.Framework;
using Yawa.Economy;
using Yawa.Feed.Core;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    public sealed class ItemTiersTests
    {
        /// <summary>Ekonomiye pahalı bir mal eklenip basamağı unutulursa ekmekle aynı çerçeveyi alır.</summary>
        [Test]
        public void Get_NeverRanksAMoreExpensiveProductLower()
        {
            ItemTier[] tiers = new EconomyConfig().Products
                .OrderBy(product => product.BasePrice)
                .Select(product => ItemTiers.Get(product.Id, product.IsCollectible ? ProductKind.Collection : ProductKind.Standard))
                .ToArray();

            Assert.That(tiers, Is.Ordered);
            Assert.That(tiers.Distinct().Count(), Is.EqualTo(4), "Her basamakta en az bir mal olmalı.");
        }

        [Test]
        public void Get_WhenProductIsThePlayersBrand_ReturnsValuable()
        {
            Assert.That(ItemTiers.Get("marka_1", ProductKind.Brand), Is.EqualTo(ItemTier.Valuable));
        }
    }
}

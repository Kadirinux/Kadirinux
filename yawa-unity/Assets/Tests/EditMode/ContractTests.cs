using System;
using NUnit.Framework;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    public sealed class ContractTests
    {
        private static readonly DateTimeOffset SeasonStart = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

        [TestCase("", "Kalem", 5, false)]
        [TestCase("A", "Kalem", 5, false)]
        [TestCase("Kaya", "", 5, false)]
        [TestCase("Kaya", "Kalem", 0, false)]
        [TestCase("Kaya", "Kalem", -1, false)]
        [TestCase("<b>Kaya", "Kalem", 5, false)]
        [TestCase("Yirmi harften uzun marka", "Kalem", 5, false)]
        [TestCase("  Kaya  ", "Kalem", 5, true)]
        public void BrandRequest_ValidatesInput(string brand, string product, int price, bool isValid)
        {
            bool isCreated = BrandRequest.TryCreate(brand, product, price, out BrandRequest? request, out string error);

            Assert.That(isCreated, Is.EqualTo(isValid));
            Assert.That(string.IsNullOrEmpty(error), Is.EqualTo(isValid));
            Assert.That(request?.BrandName, Is.EqualTo(isValid ? "Kaya" : null));
        }

        [Test]
        public void ChangeRatio_ComparesLastTwoPrices()
        {
            var product = new ProductView("elma", "Elma", ProductKind.Standard, 10m, new[] { 99m, 10m, 12m });

            Assert.That(product.ChangeRatio, Is.EqualTo(0.2m));
        }

        [Test]
        public void ChangeRatio_IsZeroWithoutHistory()
        {
            var product = new ProductView("elma", "Elma", ProductKind.Standard, 10m, new[] { 10m });

            Assert.That(product.ChangeRatio, Is.Zero);
        }

        [TestCase(-1, 0f)]
        [TestCase(5, 0.5f)]
        [TestCase(20, 1f)]
        public void Season_ClampsProgressAndRemaining(int elapsedDays, float expectedProgress)
        {
            var season = new SeasonView(SeasonStart, SeasonStart.AddDays(10), SeasonStart.AddDays(elapsedDays), false);

            Assert.That(season.Progress, Is.EqualTo(expectedProgress));
            Assert.That(season.Remaining, Is.GreaterThanOrEqualTo(TimeSpan.Zero));
        }
    }
}

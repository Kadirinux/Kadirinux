using System;
using System.Linq;
using NUnit.Framework;
using Yawa.Shared.Contracts;

namespace Yawa.Tests.EditMode
{
    public sealed class ContractTests
    {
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
        public void ChangeRatio_ComparesWithOneDayAgo()
        {
            decimal[] history = Enumerable.Repeat(99m, 5).Concat(Enumerable.Repeat(10m, 24)).Append(12m).ToArray();

            Assert.That(CreateProduct(history).ChangeRatio, Is.EqualTo(0.2m));
        }

        [Test]
        public void ChangeRatio_IsZeroWithoutHistory() => Assert.That(CreateProduct(10m).ChangeRatio, Is.Zero);

        [TestCase(720, 0f)]
        [TestCase(360, 0.5f)]
        [TestCase(0, 1f)]
        [TestCase(-5, 1f)]
        public void Season_ClampsProgressAndRemaining(int hoursLeft, float expectedProgress)
        {
            var season = new SeasonView(1, 1, 30, hoursLeft, 720, false);

            Assert.That(season.Progress, Is.EqualTo(expectedProgress));
            Assert.That(season.Remaining, Is.GreaterThanOrEqualTo(TimeSpan.Zero));
        }

        private static ProductView CreateProduct(params decimal[] history) =>
            new ProductView("elma", "Elma", "elma", ProductKind.Standard, history, null);
    }
}

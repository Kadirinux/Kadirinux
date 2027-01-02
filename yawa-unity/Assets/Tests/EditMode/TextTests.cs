using System;
using NUnit.Framework;
using Yawa.Shared.Text;

namespace Yawa.Tests.EditMode
{
    public sealed class TextTests
    {
        [TestCase("indirim ışığı", "İNDİRİM IŞIĞI")]
        [TestCase("çöğüş", "ÇÖĞÜŞ")]
        public void ToUpper_FollowsTurkishRules(string input, string expected) =>
            Assert.That(TurkishText.ToUpper(input), Is.EqualTo(expected));

        [TestCase("Altın Külçe", "ALTIN", true)]
        [TestCase("Elmas Kılıç", " kılıç ", true)]
        [TestCase("Elma", "", true)]
        [TestCase("Elma", "araba", false)]
        public void ContainsIgnoreCase_MatchesTurkishLetters(string text, string query, bool expected) =>
            Assert.That(TurkishText.ContainsIgnoreCase(text, query), Is.EqualTo(expected));

        [TestCase("1234567", "1.234.567 Yawa")]
        [TestCase("0", "0 Yawa")]
        [TestCase("17.6", "18 Yawa")]
        public void Money_UsesTurkishSeparators(string value, string expected) =>
            Assert.That(YawaFormat.Money(Parse(value)), Is.EqualTo(expected));

        [TestCase("0.1226", "+12,3%")]
        [TestCase("-0.05", "-5%")]
        [TestCase("0", "0%")]
        public void SignedPercent_AlwaysShowsDirection(string ratio, string expected) =>
            Assert.That(YawaFormat.SignedPercent(Parse(ratio)), Is.EqualTo(expected));

        [TestCase("12", "12")]
        [TestCase(" 125 ", "125")]
        [TestCase("1.250", "1250")]
        [TestCase("1.250.000", "1250000")]
        [TestCase("12345", "12345")]
        public void TryParsePrice_AcceptsTurkishInput(string input, string expected)
        {
            Assert.That(YawaFormat.TryParsePrice(input, out decimal price), Is.True);
            Assert.That(price, Is.EqualTo(Parse(expected)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("0")]
        [TestCase("-5")]
        [TestCase("12.5")]
        [TestCase("12,50")]
        [TestCase("1.25")]
        [TestCase("1234.567")]
        [TestCase("1,234")]
        [TestCase("1,")]
        [TestCase(",5")]
        [TestCase("1,2,3")]
        [TestCase("1 2")]
        [TestCase("elma")]
        [TestCase("1000000001")]
        [TestCase("99999999999999999999999999999999")]
        public void TryParsePrice_RejectsUnsafeInput(string? input) =>
            Assert.That(YawaFormat.TryParsePrice(input, out _), Is.False);

        [Test]
        public void Countdown_SwitchesFromDaysToHours()
        {
            Assert.That(YawaFormat.Countdown(new TimeSpan(2, 5, 0, 0)), Is.EqualTo("2 gün 5 saat"));
            Assert.That(YawaFormat.Countdown(TimeSpan.FromHours(3)), Is.EqualTo("3 saat"));
            Assert.That(YawaFormat.Countdown(TimeSpan.Zero), Is.EqualTo("Sezon bitti"));
            Assert.That(YawaFormat.GameCountdown(new TimeSpan(29, 18, 0, 0)), Is.EqualTo("29 oyun günü"));
            Assert.That(YawaFormat.GameCountdown(TimeSpan.FromHours(5)), Is.EqualTo("5 oyun saati"));
            Assert.That(YawaFormat.GameCountdown(TimeSpan.Zero), Is.EqualTo("Sezon bitti"));
        }

        private static decimal Parse(string value) =>
            decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
    }
}

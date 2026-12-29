#nullable enable
using System.Text.Json;
using NUnit.Framework;

namespace Yawa.Economy.Tests
{
    /// <summary>System.Text.Json Unity'de bulunmadığı için yalnızca dotnet ile çalışır.</summary>
    public sealed class SaveRoundTripTests
    {
        [TestCase(0)]
        [TestCase(400)]
        public void should_continueIdentically_when_gameIsSavedAndLoaded(int hoursBeforeSave)
        {
            SinglePlayerWorld original = SinglePlayerWorld.CreateNew("Kadir", 5UL);
            Advance(original, hoursBeforeSave);
            string save = JsonSerializer.Serialize(original.Engine.State);
            SinglePlayerWorld loaded = SinglePlayerWorld.Load(JsonSerializer.Deserialize<EconomyState>(save)!);

            Advance(original, 400);
            Advance(loaded, 400);

            Assert.That(loaded.Engine.State.RandomState, Is.EqualTo(original.Engine.State.RandomState));
            Assert.That(loaded.Engine.State.NextId, Is.EqualTo(original.Engine.State.NextId));
            AssertSame(loaded.Engine.State.Listings, original.Engine.State.Listings);
            AssertSame(loaded.Engine.State.Products, original.Engine.State.Products);
            AssertSame(loaded.Engine.GetLeaderboard(), original.Engine.GetLeaderboard());
        }

        private static void AssertSame<T>(T actual, T expected) =>
            Assert.That(JsonSerializer.Serialize(actual), Is.EqualTo(JsonSerializer.Serialize(expected)));

        private static void Advance(SinglePlayerWorld world, int hours)
        {
            for (int hour = 0; hour < hours; hour++)
            {
                world.AdvanceHour();
            }
        }
    }
}

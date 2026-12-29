using System.Linq;
using NUnit.Framework;
using Yawa.Bazaar.Core;

namespace Yawa.Bazaar.Tests
{
    /// <summary>Oyunu dokunarak baştan sona oynar: hiçbir ekran takılmamalı, hiçbir çizim sınırı aşılmamalı.</summary>
    public sealed class PlayTests
    {
        // Tek ağdaki köşe sınırı 65000; aşılırsa parçalar sessizce kaybolur.
        private const int SafeVertices = 62000;

        [TestCase(780f, 0.93f)]
        [TestCase(600f, 0.6f)]
        public void Season_CanBePlayedByTouchAlone_ToItsEnd(float height, float aim)
        {
            var player = new TouchPlayer(null, height, aim);

            player.PlayUntil(() => player.Game.Scene is ResultScene);

            Profile saved = Profile.Read(player.Save);
            Assert.That(saved.HasSeenTutorial, Is.True);
            Assert.That(saved.Unfinished, Is.Null, "Biten sezon yeniden açılmamalı.");
            Assert.That(player.MostVertices, Is.LessThan(SafeVertices));
            Assert.That(Lettering.Missing, Is.Empty, "Yazı tipinde olmayan harf var: " + string.Join(" ", Lettering.Missing));
        }

        [Test]
        public void ClosingTheGame_KeepsTheMorningOfThatDay()
        {
            var player = new TouchPlayer(null, 780f);
            player.PlayUntil(() => player.Game.Scene is StreetScene street && street.Season.Day == 2);

            var again = new TouchPlayer(player.Save, 780f);
            again.PlayUntil(() => again.Game.Scene is StreetScene);

            var reopened = (StreetScene)again.Game.Scene;
            Assert.That(reopened.Season.Day, Is.EqualTo(2));
            Assert.That(reopened.Season.Money, Is.EqualTo(((StreetScene)player.Game.Scene).Season.Money));
        }

        [Test]
        public void InterruptedHold_MakesNoOffer()
        {
            var player = new TouchPlayer(null, 780f);
            player.PlayUntil(() => player.Game.Scene is SellScene sell && sell.Season.Haggle != null);
            var scene = (SellScene)player.Game.Scene;
            player.Run(0.4f);
            Box hold = player.Game.Stage.Touch.Find(SellScene.HoldId)!.Value;

            player.Game.PointerDown(hold.CenterX, hold.CenterY);
            player.Run(0.3f);
            player.Game.PointerCancel();
            player.Run(0.3f);

            Assert.That(scene.Season.Haggle, Is.Not.Null);
            Assert.That(scene.Season.SalesToday, Is.Empty);
        }

        [Test]
        public void EveryModeAndPage_OpensFromTitle_AndBackReturns()
        {
            string save = new Profile { HasSeenTutorial = true }.Write();
            foreach (string choice in Enumerable.Range(0, 4).Select(index => "choice" + index))
            {
                var player = new TouchPlayer(save, 780f);
                Assert.That(player.TapOn(choice, 1f), Is.True, choice);
                Assert.That(player.Game.Scene, Is.Not.InstanceOf<TitleScene>(), choice);
                Assert.That(player.Game.Back(), Is.True);
                player.Run(1f);
                Assert.That(player.Game.Scene, Is.InstanceOf<TitleScene>(), choice);
            }
        }

        [Test]
        public void Race_EndsWithRecord()
        {
            var player = new TouchPlayer(new Profile { HasSeenTutorial = true }.Write(), 780f);
            player.TapOn("choice1", 1f);

            player.PlayUntil(() => player.Game.Scene is ResultScene);

            Assert.That(Profile.Read(player.Save).RaceBest, Is.GreaterThan(0));
        }
    }
}

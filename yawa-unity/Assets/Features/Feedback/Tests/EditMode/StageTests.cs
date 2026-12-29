using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;
using Yawa.Shared.Art;

namespace Yawa.Feedback.Tests
{
    public sealed class StageTests
    {
        private const float Frame = 1f / 60f;
        private const float LongestCueSeconds = 4f;

        private static readonly FeedbackCue[] AllCues = (FeedbackCue[])Enum.GetValues(typeof(FeedbackCue));
        private static readonly FeedbackTarget[] AllTargets = (FeedbackTarget[])Enum.GetValues(typeof(FeedbackTarget));

        [TestCaseSource(nameof(AllCues))]
        public void EveryCue_IsHeard_ThenLeavesNothingBehind(FeedbackCue cue)
        {
            var stage = new FeedbackStage();
            int sounds = 0;
            stage.SoundRequested += (_, pitch) =>
            {
                sounds++;
                Assert.That(pitch, Is.InRange(0.5f, 2f));
            };

            stage.Play(cue, CreateScene());
            Run(stage, LongestCueSeconds);

            Assert.That(sounds, Is.GreaterThan(0));
            Assert.That(stage.IsBusy, Is.False);
            Assert.That(stage.CollectTexts(), Is.Empty);
            Assert.That(AllTargets.All(target => stage.GetPose(target).IsRest), Is.True);
        }

        [TestCaseSource(nameof(AllCues))]
        public void EveryFrame_DrawsFinitePointsInsideTheMeshLimit(FeedbackCue cue)
        {
            var stage = new FeedbackStage();
            var painter = new Painter { PixelSize = 0.4f };
            foreach (string icon in ProductArt.KnownProductIds.Append("oyuncu_markasi"))
            {
                FeedbackScene scene = CreateScene();
                scene.IconKey = icon;
                stage.Play(cue, scene);
            }

            for (float time = 0f; time < LongestCueSeconds; time += Frame)
            {
                stage.Update(Frame);
                painter.Clear();
                stage.Draw(painter);
                Assert.That(painter.VertexCount, Is.LessThan(Painter.MaxVertices));
                for (int index = 0; index < painter.VertexCount; index++)
                {
                    Point point = painter.Positions[index];
                    Assert.That(!float.IsNaN(point.X + point.Y) && !float.IsInfinity(point.X + point.Y), Is.True, $"{cue} {time}");
                }
            }
        }

        [TestCaseSource(nameof(AllCues))]
        public void ReducedMotion_KeepsSoundButMovesNothing(FeedbackCue cue)
        {
            var stage = new FeedbackStage { ReducedMotion = true };
            int sounds = 0;
            stage.SoundRequested += (_, __) => sounds++;
            stage.Play(cue, CreateScene());
            var places = new Dictionary<string, (float X, float Y)>();
            for (float time = 0f; time < LongestCueSeconds; time += Frame)
            {
                stage.Update(Frame);
                Assert.That(AllTargets.All(target => stage.GetPose(target).IsRest), Is.True);
                foreach (TextSprite text in stage.CollectTexts())
                {
                    if (places.TryGetValue(text.Text, out (float X, float Y) first))
                    {
                        Assert.That((text.X, text.Y), Is.EqualTo(first));
                    }

                    places[text.Text] = (text.X, text.Y);
                }
            }

            Assert.That(sounds, Is.GreaterThan(0));
        }

        [Test]
        public void Sale_CoinSoundsClimbOneSemitoneEach()
        {
            List<float> pitches = CollectPitches(FeedbackCue.Sold, SoundCue.CoinTick);

            Assert.That(pitches.Count, Is.GreaterThan(3));
            for (int index = 1; index < pitches.Count; index++)
            {
                Assert.That(pitches[index] / pitches[index - 1], Is.EqualTo(1.0595f).Within(0.001f));
            }
        }

        [TestCase(FeedbackCue.SmallLoss)]
        [TestCase(FeedbackCue.BigLoss)]
        public void Loss_IsNeverCelebrated(FeedbackCue cue)
        {
            var stage = new FeedbackStage();
            var heard = new List<SoundCue>();
            stage.SoundRequested += (sound, _) => heard.Add(sound);
            stage.Play(cue, CreateScene());
            var tones = new HashSet<TextTone>();
            for (float time = 0f; time < LongestCueSeconds; time += Frame)
            {
                stage.Update(Frame);
                tones.UnionWith(stage.CollectTexts().Select(text => text.Tone));
            }

            Assert.That(tones, Is.EquivalentTo(new[] { TextTone.Loss }));
            Assert.That(heard, Has.None.EqualTo(SoundCue.CoinTick).And.None.EqualTo(SoundCue.Coins).And.None.EqualTo(SoundCue.Fanfare));
        }

        [Test]
        public void Purchase_ShakesNothingAndBumpsStorageWhenGoodsArrive()
        {
            var stage = new FeedbackStage();
            stage.Play(FeedbackCue.Purchased, CreateScene());
            Run(stage, 0.4f);
            Assert.That(stage.GetPose(FeedbackTarget.StorageTab).IsRest, Is.True, "Ürün varmadan sekme sekti.");
            Run(stage, 0.25f);
            Assert.That(stage.GetPose(FeedbackTarget.StorageTab).ScaleY, Is.GreaterThan(1.02f));
        }

        [Test]
        public void Ceremony_CanBeSkippedByTouch_OthersKeepPlaying()
        {
            var stage = new FeedbackStage();
            stage.Play(FeedbackCue.BrandCreated, CreateScene());
            stage.Play(FeedbackCue.Sold, CreateScene());
            Run(stage, 0.6f);
            Assert.That(stage.CollectTexts().Any(text => text.Text == "Kaya"), Is.True);

            Assert.That(stage.SkipCeremony(), Is.True);

            Assert.That(stage.CollectTexts().Any(text => text.Text == "Kaya"), Is.False);
            Assert.That(stage.CollectTexts().Any(text => text.Text.StartsWith("+", StringComparison.Ordinal)), Is.True);
            Assert.That(stage.SkipCeremony(), Is.False);
        }

        [Test]
        public void LongFreeze_DoesNotSwallowTheEffect()
        {
            var stage = new FeedbackStage();
            stage.Play(FeedbackCue.TaxPaid, CreateScene());
            stage.Update(30f);
            Assert.That(stage.IsBusy, Is.True);
        }

        private static List<float> CollectPitches(FeedbackCue cue, SoundCue wanted)
        {
            var stage = new FeedbackStage();
            var pitches = new List<float>();
            stage.SoundRequested += (sound, pitch) =>
            {
                if (sound == wanted)
                {
                    pitches.Add(pitch);
                }
            };
            stage.Play(cue, CreateScene());
            Run(stage, LongestCueSeconds);
            return pitches;
        }

        private static FeedbackScene CreateScene() => new FeedbackScene { IconKey = "elma", AmountText = "12,50", Title = "Kaya" };

        private static void Run(FeedbackStage stage, float seconds)
        {
            for (float time = 0f; time < seconds; time += Frame)
            {
                stage.Update(Frame);
            }
        }
    }
}

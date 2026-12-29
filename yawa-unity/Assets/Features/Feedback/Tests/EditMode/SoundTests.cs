using System;
using System.Linq;
using NUnit.Framework;
using Yawa.Feedback.Core;

namespace Yawa.Feedback.Tests
{
    public sealed class SoundTests
    {
        private const float MaxSeconds = 2f;

        private static readonly SoundCue[] AllSounds = (SoundCue[])Enum.GetValues(typeof(SoundCue));

        [TestCaseSource(nameof(AllSounds))]
        public void EverySound_IsAudible_NeverClips_AndEndsSilent(SoundCue cue)
        {
            float[] samples = SoundBank.Render(cue);

            Assert.That(samples.All(sample => !float.IsNaN(sample)), Is.True);
            Assert.That(samples.Max(Math.Abs), Is.InRange(0.15f, 0.8f));
            Assert.That(samples.Length / (float)SoundBank.SampleRate, Is.LessThanOrEqualTo(MaxSeconds));
            Assert.That(Math.Abs(samples[0]), Is.LessThan(0.05f), "Baştaki sıçrama çıtlama yapar.");
            Assert.That(Math.Abs(samples[samples.Length - 1]), Is.LessThan(0.001f), "Ses kesilerek bitiyor.");
        }

        [Test]
        public void FrequentSounds_AreShortAndQuieterThanRareOnes()
        {
            float[] tap = SoundBank.Render(SoundCue.Tap), seal = SoundBank.Render(SoundCue.Seal);

            Assert.That(tap.Length, Is.LessThan(SoundBank.SampleRate / 8));
            Assert.That(tap.Max(Math.Abs), Is.LessThan(seal.Max(Math.Abs)));
        }

        [Test]
        public void Rendering_IsRepeatable() =>
            Assert.That(SoundBank.Render(SoundCue.Fanfare), Is.EqualTo(SoundBank.Render(SoundCue.Fanfare)));
    }
}

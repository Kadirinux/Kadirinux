using System;
using NUnit.Framework;
using Yawa.Companions.Core;

namespace Yawa.Companions.Tests
{
    public sealed class AnimationTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void EveryReaction_HasClipWithValidEffects([Values] Reaction reaction)
        {
            Clip clip = ClipLibrary.Get(reaction);
            foreach (Clip.EffectCue cue in clip.Effects) Assert.That(cue.Time, Is.LessThan(clip.Duration));
        }

        [Test]
        public void Idle_NeverFreezes([Values] CompanionId id)
        {
            CompanionAnimator animator = Create(id);
            float previous = 0f;
            int still = 0;
            for (int i = 0; i < 1200; i++)
            {
                animator.Update(Frame);
                float now = animator.Pose[Channel.Squash] + animator.Pose[Channel.HeadTilt] + animator.Pose[Channel.Lean];
                still = Math.Abs(now - previous) < 1e-7f ? still + 1 : 0;
                Assert.That(still, Is.LessThan(5), $"{id} {i}. karede dondu");
                previous = now;
            }
        }

        [Test]
        public void Idle_Blinks([Values] CompanionId id)
        {
            CompanionAnimator animator = Create(id);
            int blinks = 0;
            bool wasClosed = false;
            for (int i = 0; i < 60 * 20; i++)
            {
                animator.Update(Frame);
                bool isClosed = animator.Pose[Channel.EyeOpen] < 0.2f;
                if (isClosed && !wasClosed) blinks++;
                wasClosed = isClosed;
            }

            Assert.That(blinks, Is.InRange(3, 14));
        }

        [Test]
        public void InterruptedReaction_DoesNotJump()
        {
            CompanionAnimator animator = Create(CompanionId.Tombik);
            animator.Play(Reaction.Buy);
            for (int i = 0; i < 16; i++) animator.Update(Frame);
            float before = animator.Pose[Channel.Y];
            Assert.That(before, Is.LessThan(-40f), "Sınama havadayken kesmeli.");
            animator.Play(Reaction.Loss);
            animator.Update(Frame);
            Assert.That(animator.Pose[Channel.Y], Is.EqualTo(before).Within(12f));
        }

        [Test]
        public void Sleep_StartsAfterInactivity_AndTouchWakes()
        {
            CompanionAnimator animator = Create(CompanionId.Hesna);
            for (int i = 0; i < 60 * 60 && !animator.IsAsleep; i++) animator.Update(Frame);
            Assert.That(animator.IsAsleep, Is.True);
            animator.NotifyActivity();
            Assert.That(animator.IsAsleep, Is.False);
        }

        [Test]
        public void ReducedMotion_RemovesJump()
        {
            CompanionAnimator animator = Create(CompanionId.Fiyaka);
            animator.ReducedMotion = true;
            animator.Play(Reaction.Brand);
            for (int i = 0; i < 120; i++)
            {
                animator.Update(Frame);
                Assert.That(animator.Pose[Channel.Y], Is.GreaterThanOrEqualTo(0f));
                Assert.That(animator.Effects.IsActive, Is.False);
            }
        }

        private static CompanionAnimator Create(CompanionId id) => new CompanionAnimator(CharacterDefinition.Get(id));
    }
}

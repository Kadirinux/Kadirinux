using System;
using Yawa.Companions.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>Tezgâha yürüyen, konuşan ve giden müşteri. Yüz ipuçları da buradan geçer.</summary>
    internal sealed class Actor
    {
        private const float WalkSeconds = 0.55f;
        private const int WaitingFrames = 3;

        private static readonly Painter Sketch = new Painter();

        private readonly CustomerArtist artist;
        private readonly CompanionAnimator motion;
        private float walk;
        private float from;
        private float to;
        private string line = string.Empty;
        private float lineTime = 10f;
        private Tell shown;
        private Print? still;
        private int waitingFrame;

        public Actor(CustomerKind kind, bool isThief, bool reducedMotion)
        {
            Kind = kind;
            waitingFrame = (int)kind;
            artist = isThief ? CustomerArtist.CreateThief() : CustomerArtist.Create(kind);
            (float energy, float eyes, Reaction fidget) = kind switch
            {
                CustomerKind.Hen => (2.2f, 1.1f, Reaction.Think),
                CustomerKind.Mouse => (1.5f, 1f, Reaction.Think),
                CustomerKind.Bear => (0.6f, 0.85f, Reaction.Shrug),
                CustomerKind.Cat => (0.7f, 0.78f, Reaction.Think),
                _ => (1f, 1f, Reaction.Shrug),
            };
            motion = new CompanionAnimator(CharacterDefinition.Extra(energy, eyes, fidget)) { ReducedMotion = reducedMotion };
            from = 330f;
            to = 0f;
        }

        public CustomerKind Kind { get; }
        public Tell Tell { get; set; }
        public bool IsSettled => walk >= WalkSeconds && to == 0f;
        public bool IsGone => walk >= WalkSeconds && to != 0f;
        public Point Mouth => artist.MouthPosition;
        public float Height => artist.Height;

        public void Leave(bool isHappy)
        {
            from = Offset;
            to = -380f;
            walk = 0f;
            if (!isHappy)
            {
                motion.Play(Reaction.Reject);
            }
        }

        public void Play(Reaction reaction) => motion.Play(reaction);

        public void Say(string text)
        {
            line = text;
            lineTime = 0f;
        }

        public void LookAt(float x, float y) => motion.LookAt(x, y);

        private float Offset => Maths.Lerp(from, to, Maths.Smooth(walk / WalkSeconds));

        public void Update(float seconds)
        {
            walk = Math.Min(WalkSeconds, walk + seconds);
            lineTime += seconds;
            int letter = (int)(lineTime * 24f);
            motion.Speech = letter < line.Length ? Viseme.For(line[letter]) : default;
            motion.NotifyActivity();
            motion.Update(seconds);
            // İpucu ansızın değil, bir göz açıp kapama süresinde belirir; oyuncu değişimi görür.
            float k = Math.Min(1f, seconds * 14f);
            shown = new Tell(Maths.Lerp(shown.Worry, Tell.Worry, k), Maths.Lerp(shown.Sweat, Tell.Sweat, k), Maths.Lerp(shown.Shake, Tell.Shake, k), Maths.Lerp(shown.Twitch, Tell.Twitch, k));
            artist.ApplyTell(motion.Pose, shown);
        }

        /// <summary>Arkada bekleyen müşteri: üç karede bir yeniden çizilir, arada son hali basılır.</summary>
        public void DrawWaiting(Painter p, float x, float y, float scale)
        {
            if (still == null || waitingFrame++ % WaitingFrames == 0)
            {
                Sketch.Clear();
                Sketch.PixelSize = p.PixelSize;
                Sketch.Push().Scale(scale, scale);
                artist.Draw(Sketch, motion, false);
                Sketch.Pop();
                still = Sketch.Copy();
            }

            p.Push().Move(x + Offset, y).Stamp(still);
            p.Pop();
        }

        public void Draw(Painter p, float x, float y, float scale)
        {
            float hop = walk < WalkSeconds ? Math.Abs(Maths.Sin(walk / WalkSeconds * 3f * 3.14f)) * 16f : 0f;
            p.Push().Move(x + Offset, y - hop).Scale(scale, scale);
            artist.Draw(p, motion, false);
            p.Pop();
        }
    }
}

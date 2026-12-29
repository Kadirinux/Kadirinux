using System;
using NUnit.Framework;
using Yawa.Companions.Core;

namespace Yawa.Companions.Tests
{
    public sealed class DrawingTests
    {
        private const float Frame = 1f / 30f;

        [Test]
        public void Fill_CoversConcaveShapeExactlyOnce()
        {
            var painter = new Painter { PixelSize = 0f };
            // L biçimi: alanı 3 birim kare. Kulak kesme yanlışsa alan büyür ya da küçülür.
            painter.Begin().To(0f, 0f).To(2f, 0f).To(2f, 1f).To(1f, 1f).To(1f, 2f).To(0f, 2f).Fill(Ink.Hex(0xFFFFFF));
            Assert.That(TotalArea(painter), Is.EqualTo(3f).Within(1e-3f));
        }

        [Test]
        public void Clip_KeepsFillInsideMask()
        {
            var painter = new Painter { PixelSize = 0f };
            painter.Begin().To(0f, 0f).To(10f, 0f).To(10f, 10f).To(0f, 10f).ClipHere();
            painter.Begin().To(5f, 5f).To(30f, 5f).To(30f, 30f).To(5f, 30f).Fill(Ink.Hex(0xFFFFFF)).EndClip();
            for (int i = 0; i < painter.VertexCount; i++)
            {
                Assert.That(painter.Positions[i].X, Is.InRange(-0.01f, 10.01f));
                Assert.That(painter.Positions[i].Y, Is.InRange(-0.01f, 10.01f));
            }

            Assert.That(TotalArea(painter), Is.EqualTo(25f).Within(1e-2f));
        }

        [Test]
        public void EveryCharacter_DrawsValidMeshInEveryReaction([Values] CompanionId id)
        {
            var painter = new Painter { PixelSize = 2f };
            CharacterArtist artist = CharacterArtist.Create(id);
            foreach (Reaction reaction in Enum.GetValues(typeof(Reaction)))
            {
                var animator = new CompanionAnimator(CharacterDefinition.Get(id));
                animator.Play(reaction);
                for (float time = 0f; time < ClipLibrary.Get(reaction).Duration + 0.5f; time += Frame)
                {
                    animator.Update(Frame);
                    painter.Clear();
                    artist.Draw(painter, animator);
                    AssertValid(painter, $"{id}/{reaction} {time:0.00}");
                }
            }
        }

        [Test]
        public void Triangles_AreClockwise_ForUiToolkit()
        {
            var painter = new Painter { PixelSize = 1f };
            var animator = new CompanionAnimator(CharacterDefinition.Get(CompanionId.Fiyaka));
            animator.Update(Frame);
            CharacterArtist.Create(CompanionId.Fiyaka).Draw(painter, animator);
            for (int i = 0; i < painter.IndexCount; i += 3) Assert.That(SignedArea(painter, i), Is.GreaterThanOrEqualTo(-1e-3f));
        }

        [Test]
        public void Draw_DoesNotAllocateOnceWarm()
        {
            var painter = new Painter { PixelSize = 1f };
            var animator = new CompanionAnimator(CharacterDefinition.Get(CompanionId.Tombik));
            CharacterArtist artist = CharacterArtist.Create(CompanionId.Tombik);
            animator.Play(Reaction.Brand);
            for (int i = 0; i < 90; i++) Step();
            animator.Play(Reaction.Brand);
            Step();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) Step();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1024), "Kare başına bellek ayrılmamalı.");

            void Step()
            {
                animator.Update(Frame);
                painter.Clear();
                artist.Draw(painter, animator);
            }
        }

        [Test]
        public void Bubble_TailReachesSpeaker()
        {
            var painter = new Painter { PixelSize = 0.5f };
            var tip = new Point(110f, 130f);
            foreach (BubbleStyle style in Enum.GetValues(typeof(BubbleStyle)))
            {
                painter.Clear();
                BubbleArtist.Draw(painter, 240f, 80f, tip, style, CharacterDefinition.Get(CompanionId.Hesna), 90f, true, 1f);
                AssertValid(painter, style.ToString());
                float nearest = float.MaxValue;
                for (int i = 0; i < painter.VertexCount; i++) nearest = Math.Min(nearest, (painter.Positions[i] - tip).Length);
                Assert.That(nearest, Is.LessThan(3f));
            }
        }

        private static void AssertValid(Painter painter, string context)
        {
            Assert.That(painter.VertexCount, Is.InRange(1, Painter.MaxVertices), context);
            Assert.That(painter.IndexCount % 3, Is.Zero, context);
            for (int i = 0; i < painter.VertexCount; i++)
            {
                Point point = painter.Positions[i];
                if (float.IsNaN(point.X) || float.IsNaN(point.Y) || Math.Abs(point.X) > 2000f || Math.Abs(point.Y) > 2000f)
                    Assert.Fail($"{context}: bozuk köşe {point.X}, {point.Y}");
            }

            for (int i = 0; i < painter.IndexCount; i++)
                if (painter.Indices[i] >= painter.VertexCount) Assert.Fail($"{context}: köşe dışı dizin");
        }

        private static float TotalArea(Painter painter)
        {
            float area = 0f;
            for (int i = 0; i < painter.IndexCount; i += 3) area += Math.Abs(SignedArea(painter, i));
            return area;
        }

        private static float SignedArea(Painter painter, int index)
        {
            Point a = painter.Positions[painter.Indices[index]], b = painter.Positions[painter.Indices[index + 1]], c = painter.Positions[painter.Indices[index + 2]];
            return ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X)) * 0.5f;
        }
    }
}

using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Yawa.Feed.Core;
using Yawa.Shared.Contracts;
using Yawa.Town.Core;

namespace Yawa.Tests.EditMode
{
    public sealed class PostWriterTests
    {
        private static readonly ProductView Apple = new ProductView("elma", "Elma", "elma", ProductKind.Standard, new[] { 10m }, null, 5, 72);

        [TestCase("Şule Çınar", "sule_cinar")]
        [TestCase("  IĞDIR İğde ", "igdir_igde")]
        [TestCase("?!", "esnaf")]
        public void Handle_IsPlainLatin(string name, string expected) => Assert.That(PostWriter.ToHandle(name), Is.EqualTo(expected));

        [Test]
        public void Likes_FallAsThePriceRises_AndGrowWithTime()
        {
            Assert.That(CountLikes(9m, 12), Is.EqualTo(36));
            Assert.That(CountLikes(11m, 12), Is.InRange(1, 35));
            Assert.That(CountLikes(13m, 12), Is.Zero);
            Assert.That(CountLikes(9m, 0), Is.Zero);
        }

        [Test]
        public void Words_StayTheSame_ForTheSamePost()
        {
            ListingView listing = CreateListing(12m, 3);
            Assert.That(PostWriter.Describe(listing, Apple), Is.Not.Empty.And.EqualTo(PostWriter.Describe(listing, Apple)));
        }

        [Test]
        public void EveryFace_IsDrawable()
        {
            var faces = Portraits.TraderNames.Select(Portraits.DrawTrader).Concat(Enumerable.Range(0, Portraits.PlayerFaceCount).Select(Portraits.DrawPlayer));
            foreach (MeshSketch face in faces)
            {
                Assert.That(face.Positions.Count, Is.GreaterThan(0));
                Assert.That(face.Positions.Count % 3, Is.Zero);
                Assert.That(face.Normals.All(normal => Math.Abs(normal.Length() - 1f) < 0.01f), Is.True);
            }
        }

        private static int CountLikes(decimal price, int hours) => PostWriter.CountLikes(CreateListing(price, hours), Apple);

        private static ListingView CreateListing(decimal price, int hours) => new ListingView("l1", "elma", "Demir", 3, price, false, hours);
    }
}

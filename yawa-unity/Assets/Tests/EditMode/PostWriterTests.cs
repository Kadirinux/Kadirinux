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
            var faces = Portraits.TraderNames.Select(Portraits.DrawTrader).Concat(Enumerable.Range(0, Portraits.PlayerFaceCount).Select(Portraits.DrawPlayer))
                .Concat(Portraits.TownspeopleNames.Select(Portraits.DrawTownsperson));
            foreach (MeshSketch face in faces)
            {
                Assert.That(face.Positions.Count, Is.GreaterThan(0));
                Assert.That(face.Positions.Count % 3, Is.Zero);
                Assert.That(face.Normals.All(normal => Math.Abs(normal.Length() - 1f) < 0.01f), Is.True);
            }
        }

        /// <summary>İki kişi aynı yüzü taşırsa oyuncu kiminle konuştuğunu yüzünden anlayamaz.</summary>
        [Test]
        public void EveryFace_IsUnique()
        {
            string[] prints = Portraits.TraderNames.Select(Portraits.DrawTrader)
                .Concat(Enumerable.Range(0, Portraits.PlayerFaceCount).Select(Portraits.DrawPlayer))
                .Concat(Portraits.TownspeopleNames.Select(Portraits.DrawTownsperson))
                .Select(face => string.Join(",", face.Colors) + string.Join(",", face.Positions))
                .ToArray();

            Assert.That(prints, Is.Unique);
        }

        [Test]
        public void EveryoneWithADream_HasTheirOwnFace()
        {
            var config = new Yawa.Economy.EconomyConfig();
            string[] people = config.Dreams.Concat(config.Chapters).Select(dream => dream.PersonName).Where(name => name != "Tombik").Distinct().ToArray();
            Assert.That(Portraits.TownspeopleNames, Is.EquivalentTo(people));
        }

        [Test]
        public void Whereabouts_NeverClaimARealPersonIsOnline()
        {
            foreach (string name in Portraits.TraderNames.Append("Tanınmayan"))
            {
                Assert.That(PostWriter.DescribeWhereabouts(name), Is.Not.Empty.And.Not.Contain("çevrimiçi"), name);
            }
        }

        private static int CountLikes(decimal price, int hours) => PostWriter.CountLikes(CreateListing(price, hours), Apple);

        private static ListingView CreateListing(decimal price, int hours) => new ListingView("l1", "elma", "Demir", 3, price, false, hours);
    }
}

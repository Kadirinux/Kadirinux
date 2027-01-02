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
        public void Words_StayTheSame_ForTheSamePost()
        {
            ListingView listing = CreateListing(12m, 3);
            Assert.That(PostWriter.Describe(listing, Apple), Is.Not.Empty.And.EqualTo(PostWriter.Describe(listing, Apple)));
        }

        [TestCase("Şule Çınar", true)]
        [TestCase("Tanınmayan", false)]
        public void Words_AreNeverPutInAPlayersMouth(string seller, bool isMine)
        {
            var listing = new ListingView("l1", "elma", seller, 3, 9m, isMine, 3);
            Assert.That(PostWriter.Describe(listing, Apple), Is.Empty);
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

        private static ListingView CreateListing(decimal price, int hours) => new ListingView("l1", "elma", "Demir", 3, price, false, hours);
    }
}

using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Yawa.Economy;
using Yawa.Town.Core;

namespace Yawa.Tests.EditMode
{
    public sealed class TownModelTests
    {
        private const int MAX_VERTICES = 260000;

        [Test]
        public void EveryModel_IsDrawable()
        {
            foreach (string name in TownModels.Names)
            {
                MeshSketch sketch = TownModels.Draw(name);
                Assert.That(sketch.Positions.Count, Is.GreaterThan(0).And.LessThan(MAX_VERTICES), name);
                Assert.That(sketch.Positions.Count % 3, Is.Zero, name);
                Assert.That(sketch.Normals.Count, Is.EqualTo(sketch.Positions.Count), name);
                Assert.That(sketch.Colors.Count, Is.EqualTo(sketch.Positions.Count), name);
                Assert.That(sketch.Positions.All(point => float.IsFinite(point.X + point.Y + point.Z)), Is.True, name);
                Assert.That(sketch.Normals.All(normal => Math.Abs(normal.Length() - 1f) < 0.01f), Is.True, name);
            }
        }

        [Test]
        public void Triangles_FaceTheirNormals()
        {
            // Ters dönen üçgen oyunda görünmez olur.
            foreach (string name in TownModels.Names.Where(name => name != TownModels.STREETS))
            {
                MeshSketch sketch = TownModels.Draw(name);
                for (int i = 0; i < sketch.Positions.Count; i += 3)
                {
                    Vector3 face = Vector3.Cross(sketch.Positions[i + 1] - sketch.Positions[i], sketch.Positions[i + 2] - sketch.Positions[i]);
                    Vector3 normal = sketch.Normals[i] + sketch.Normals[i + 1] + sketch.Normals[i + 2];
                    Assert.That(Vector3.Dot(face, normal), Is.GreaterThan(0f), $"{name} {i / 3}. üçgen");
                }
            }
        }

        [Test]
        public void EveryProduct_HasModel_AndBasicsHaveShop()
        {
            foreach (ProductDefinition product in new EconomyConfig().Products)
            {
                Assert.That(TownModels.Names, Does.Contain(TownModels.ForGood(product.Id)));
                Assert.That(TownLayout.Places.Any(place => place.Id == product.Id), Is.EqualTo(!product.IsCollectible), product.Id);
            }

            foreach (TownPlace place in TownLayout.Places)
            {
                Assert.That(TownModels.Names, Does.Contain(TownModels.ForPlace(place.Id)));
            }
        }

        [Test]
        public void SleepingShops_HaveBoards_ExceptTheSquare()
        {
            foreach (TownPlace place in TownLayout.Places.Where(place => new EconomyConfig().Products.Any(product => product.Id == place.Id)))
            {
                Assert.That(TownModels.Names, Does.Contain("boards:" + place.Id));
            }
        }

        [Test]
        public void School_IsWiderThanTall()
        {
            // Eski okul gökdelen gibi duruyordu; iki katlı bir köy okulu enine uzanır.
            MeshSketch school = TownModels.Draw(TownModels.ForPlace("bilgisayar"));
            float width = school.Positions.Max(point => point.X) - school.Positions.Min(point => point.X);
            float height = school.Positions.Max(point => point.Y) - school.Positions.Min(point => point.Y);

            Assert.That(width, Is.GreaterThan(height));
        }

        [Test]
        public void UnknownModel_IsRejected_ButPlayerBrandGetsBox()
        {
            Assert.That(() => TownModels.Draw("place:yok"), Throws.ArgumentException);
            Assert.That(TownModels.Draw(TownModels.ForGood("brand-1")).Positions, Is.Not.Empty);
        }

        [Test]
        public void ToTown_TurnsTheFrontTowardsStreet()
        {
            TownPlace bakery = TownLayout.Places.First(place => place.Id == "ekmek");
            TownPlace apple = TownLayout.Places.First(place => place.Id == "elma");

            Assert.That(bakery.ToTown(Vector3.UnitZ).Z, Is.EqualTo(bakery.Z + 1f).Within(0.001f));
            Assert.That(apple.ToTown(Vector3.UnitZ).X, Is.EqualTo(apple.X + 1f).Within(0.001f));
        }
    }
}

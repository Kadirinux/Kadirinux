using System.Linq;
using NUnit.Framework;
using Yawa.Economy;
using Yawa.Feed.Core;
using Yawa.Town.Core;

namespace Yawa.Tests.EditMode
{
    public sealed class TownStoryTests
    {
        /// <summary>Ekonomiye hayal eklenip öyküsü ya da yapısı unutulursa kasaba ekranı açılmaz.</summary>
        [Test]
        public void EveryDream_HasAStoryAndADrawablePlace()
        {
            foreach (DreamDefinition dream in new EconomyConfig().Dreams)
            {
                TownStory story = TownStory.Get(dream.Id);

                Assert.That(story.Wish, Is.Not.Empty, dream.Id);
                Assert.That(story.Thanks, Is.Not.Empty, dream.Id);
                Assert.That(TownModels.Names, Does.Contain(TownModels.ForPlace(story.PlaceId)), dream.Id);
            }
        }

        [Test]
        public void EveryChapter_ContinuesAnOpenedPlace_AndEveryoneLeavesANote()
        {
            var config = new EconomyConfig();
            foreach (DreamDefinition chapter in config.Chapters)
            {
                TownStory story = TownStory.Get(chapter.Id);

                Assert.That(story.PlaceId, Is.EqualTo(TownStory.Get(chapter.PlaceDreamId!).PlaceId), chapter.Id);
                Assert.That(new[] { story.Wish, story.Thanks, story.Title }, Has.None.Empty, chapter.Id);
                Assert.That(config.Products.Select(product => product.Id), Does.Contain(story.Prop), chapter.Id);
            }

            foreach (DreamDefinition dream in config.Dreams.Concat(config.Chapters))
            {
                Assert.That(AwayNotes.Get(dream.Id), Is.Not.Empty, dream.Id);
            }
        }
    }
}

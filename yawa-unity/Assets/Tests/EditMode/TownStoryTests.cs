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
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;
using Yawa.Session;
using Yawa.Shared.Contracts;

namespace Yawa.Feedback.Tests
{
    /// <summary>Gerçek ekonominin haberleri doğru efekte ve tutara dönüşüyor mu?</summary>
    public sealed class NoticeTests
    {
        private const int SeasonHours = 720;

        [TestCase(1, FeedbackCue.SmallLoss, "5,1")]
        [TestCase(5, FeedbackCue.BigLoss, "25,5")]
        public void Loss_ShowsTheRealLoss_AndAgreesWithTheCompanion(int quantity, FeedbackCue expected, string amount)
        {
            GameSnapshot snapshot = EconomyGameSession.CreateNew("Tüccar", 7UL).Current;
            var notice = new SessionNotice(SessionNoticeKind.SoldWithLoss, string.Empty, "elma", 5m * quantity, -5.1m * quantity);
            var scene = new FeedbackScene();

            Assert.That(NoticeFeedback.Describe(notice, snapshot, scene), Is.EqualTo(expected));
            Assert.That(scene.AmountText, Is.EqualTo(amount));
            Assert.That(scene.IconKey, Is.EqualTo("elma"));
        }

        [Test]
        public void Follower_IsNamed_ToBothEffectAndCompanion()
        {
            GameSnapshot snapshot = EconomyGameSession.CreateNew("Tüccar", 7UL).Current;
            var notice = new SessionNotice(SessionNoticeKind.FollowerGained, string.Empty, personName: "Kaya");
            var scene = new FeedbackScene();

            Assert.That(NoticeFeedback.Describe(notice, snapshot, scene), Is.EqualTo(FeedbackCue.FollowerGained));
            Assert.That(scene.Title, Is.EqualTo("Kaya"));
            Assert.That(CompanionCues.FromNotice(notice, snapshot, out EventDetails details), Is.EqualTo(CompanionEvent.GotFollower));
            Assert.That(details.TryGet(Slot.Person, out string person) && person == "Kaya", Is.True);
        }

        [Test]
        public void WholeSeason_EveryNoticeCanBePlayed()
        {
            EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", 3UL);
            var stage = new FeedbackStage();
            var played = new HashSet<FeedbackCue>();
            session.NoticeRaised += notice =>
            {
                var scene = new FeedbackScene();
                FeedbackCue cue = NoticeFeedback.Describe(notice, session.Current, scene);
                stage.Play(cue, scene);
                played.Add(cue);
            };
            for (int hour = 0; hour < SeasonHours; hour++)
            {
                session.Tick(EconomyGameSession.RealTimePerHour);
                stage.Update(0.1f);
            }

            Assert.That(played, Does.Contain(FeedbackCue.SeasonEnded).And.Contain(FeedbackCue.NewsPublished));
        }
    }
}

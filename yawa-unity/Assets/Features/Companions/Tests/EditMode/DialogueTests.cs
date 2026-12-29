using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Yawa.Companions.Core;

namespace Yawa.Companions.Tests
{
    public sealed class DialogueTests
    {
        private const float Frame = 1f / 60f;
        private const int MaxWords = 12;
        private const int MaxLetters = 64;

        private static EventDetails AllDetails() => new EventDetails()
            .With(Slot.Item, "Bilgisayar").With(Slot.Person, "Çağrı Şükrüoğlu").With(Slot.Brand, "Işıltı Çarşısı")
            .With(Slot.Price, 1250.5).With(Slot.BoughtFor, 1400).With(Slot.Amount, 149.5).With(Slot.Days, 3);

        [Test]
        public void EveryLine_FitsBubble()
        {
            var lines = AllEvents().SelectMany(e => DialogueLibrary.Get(e).Lines.Append(DialogueLibrary.Get(e).FollowUp)).Where(l => l != null)
                .Concat(Enum.GetValues(typeof(CompanionId)).Cast<CompanionId>().SelectMany(DialogueLibrary.GetPokeLines))
                .Concat(TutorialScript.FirstMinutes.Select(s => s.Line.Text));
            foreach (string template in lines)
            {
                Assert.That(DialogueLibrary.TryFormat(template, AllDetails(), out string text), Is.True, template);
                Assert.That(text.Split(' ', '\u00A0').Length, Is.LessThanOrEqualTo(MaxWords), text);
                Assert.That(text.Length, Is.LessThanOrEqualTo(MaxLetters), text);
                Assert.That(Regex.IsMatch(template, @"\}['’]"), Is.False, "Yer tutucuya ek getirilmemeli: " + template);
            }
        }

        [Test]
        public void EveryEvent_HasLineWithoutDetails()
        {
            // Ayrıntı gelmeyen olaylar da konuşabilmeli; vergi, teklif ve zarar açıklaması dışında.
            var needsDetails = new[] { CompanionEvent.Tax, CompanionEvent.BigLoss };
            foreach (CompanionEvent companionEvent in AllEvents().Except(needsDetails))
                Assert.That(DialogueLibrary.Get(companionEvent).Lines.Any(l => DialogueLibrary.TryFormat(l, EventDetails.None, out _))
                            || companionEvent == CompanionEvent.OfferReceived, Is.True, companionEvent.ToString());
        }

        [Test]
        public void PlayerText_CannotInjectTags()
        {
            EventDetails details = new EventDetails().With(Slot.Person, "<size=90>Hacı{fiyat}\n");
            DialogueLibrary.TryFormat("{kisi}", details, out string text);
            Assert.That(text, Does.Not.Contain("<").And.Not.Contain("{").And.Not.Contain("\n"));
        }

        [TestCase(2, "2")]
        [TestCase(1250.5, "1.250,5")]
        [TestCase(1000000, "1.000.000")]
        [TestCase(0.05, "0,05")]
        [TestCase(-12, "−12")]
        [TestCase(-0.001, "0")]
        [TestCase(9.999, "10")]
        public void Numbers_UseTurkishFormat(double value, string expected) => Assert.That(TurkishFormat.Number(value), Is.EqualTo(expected));

        [Test]
        public void Typewriter_PausesAtSentence_ButNotInsideNumber()
        {
            Assert.That(SecondsToType("Bir. İki"), Is.GreaterThan(SecondsToType("Biri İki") + 0.1f));
            Assert.That(SecondsToType("1.250 mal"), Is.EqualTo(SecondsToType("12250 mal")).Within(0.02f));
        }

        [Test]
        public void Mouth_ClosesOnBilabials_AndRoundsOnRoundVowels()
        {
            Assert.That(Viseme.For('m').Open, Is.Zero);
            Assert.That(Viseme.For('ü').Wide, Is.LessThan(-0.5f));
            Assert.That(Viseme.For('İ').Wide, Is.GreaterThan(0.5f));
            Assert.That(Viseme.For('ı').Wide, Is.Not.EqualTo(Viseme.For('i').Wide));
        }

        [Test]
        public void Tap_FirstCompletesText_ThenCloses()
        {
            var stage = new CompanionStage();
            stage.Raise(CompanionEvent.Purchased);
            Run(stage, 1f);
            Assert.That(stage.IsTyping, Is.True);
            stage.Tap();
            Assert.That(stage.IsTyping, Is.False);
            Assert.That(stage.HasBubble, Is.True);
            stage.Tap();
            Run(stage, 0.3f);
            Assert.That(stage.HasBubble, Is.False);
        }

        [Test]
        public void SpeakerChange_BringsRightCharacter()
        {
            var stage = new CompanionStage();
            stage.Raise(CompanionEvent.Purchased);
            Run(stage, 1.2f);
            Assert.That(stage.Active, Is.EqualTo(CompanionId.Tombik));
            stage.Raise(CompanionEvent.Tax, new EventDetails().With(Slot.Amount, 12));
            Run(stage, 1.6f);
            Assert.That(stage.Active, Is.EqualTo(CompanionId.Hesna));
            Assert.That(stage.Line.Speaker, Is.EqualTo(CompanionId.Hesna));
        }

        [Test]
        public void Chatter_IsLimitedPerSession()
        {
            var stage = new CompanionStage();
            int spoken = 0;
            stage.LineStarted += _ => spoken++;
            for (int i = 0; i < 12; i++)
            {
                stage.Raise(CompanionEvent.NewsUp);
                Run(stage, 40f);
            }

            Assert.That(spoken, Is.EqualTo(CompanionStage.MaxChatterPerSession));
        }

        [Test]
        public void RepeatedAnswers_GoSilentButStillReact()
        {
            var stage = new CompanionStage();
            int spoken = 0;
            stage.LineStarted += _ => spoken++;
            for (int i = 0; i < 6; i++)
            {
                stage.Raise(CompanionEvent.Purchased);
                Run(stage, 6f);
            }

            Assert.That(spoken, Is.EqualTo(2));
            stage.Raise(CompanionEvent.Purchased);
            Assert.That(stage.Animator.IsPlaying, Is.True);
        }

        [Test]
        public void Tutorial_RunsToEnd_AndRemembersProgress()
        {
            var stage = new CompanionStage();
            var progress = new MemoryProgress();
            var tutorial = new TutorialRunner(stage, progress);
            tutorial.Start();
            var speakers = new HashSet<CompanionId>();
            for (int i = 0; i < 20 && tutorial.IsRunning; i++)
            {
                Run(stage, 6f);
                TutorialStep step = tutorial.Current;
                speakers.Add(step.Line.Speaker);
                Assert.That(stage.Line, Is.SameAs(step.Line), "Eylem bekleyen balon süreyle kapanmamalı.");
                if (step.CompletesOn == TutorialTrigger.Tap) stage.Tap();
                else
                {
                    stage.Tap();
                    Assert.That(tutorial.Current, Is.SameAs(step), "Eylem isteyen adım dokunuşla geçilmemeli.");
                    tutorial.Notify(step.CompletesOn);
                }

                Run(stage, 0.5f);
            }

            Assert.That(tutorial.IsFinished, Is.True);
            Assert.That(stage.IsTutorialActive, Is.False);
            Assert.That(speakers.Count, Is.EqualTo(CharacterDefinition.Count), "Öğretici dört karakteri de tanıtmalı.");
        }

        [Test]
        public void Tutorial_ResumesAndSkips()
        {
            var stage = new CompanionStage();
            var tutorial = new TutorialRunner(stage, new MemoryProgress { NextStep = 3 });
            tutorial.Start();
            Assert.That(tutorial.Current, Is.SameAs(TutorialScript.FirstMinutes[3]));
            Run(stage, 2f);
            tutorial.Skip();
            Run(stage, 0.5f);
            Assert.That(tutorial.IsFinished, Is.True);
            Assert.That(stage.HasBubble, Is.False);
        }

        [Test]
        public void Bubble_StaysAboveCharacter_DuringEveryReaction([Values] CompanionId id, [Values] Reaction reaction)
        {
            // Balon altı ile gövde arasındaki 19 px boşluğun konuşma ölçeğindeki (0,44) karşılığı.
            const float FreeGap = 19f / 0.44f;
            var stage = new CompanionStage();
            var painter = new Painter { PixelSize = 1f };
            stage.Show(id);
            Run(stage, 1f);
            stage.Animator.Play(reaction);
            int coveredFrames = 0;
            for (float time = 0f; time < 2f; time += Frame)
            {
                stage.Update(Frame);
                painter.Clear();
                stage.Draw(painter);
                float overlap = stage.Artist.DrawnHeight - stage.Artist.Height - stage.BubbleLift;
                // Balon bir önceki karenin çizimini izler; tek karelik gecikme gözle görülmez, ikincisi hatadır.
                coveredFrames = overlap < FreeGap ? 0 : coveredFrames + 1;
                Assert.That(coveredFrames, Is.LessThan(2), $"{id} {reaction} {time:0.00}. saniyede balona girdi");
            }
        }

        [Test]
        public void Tutorial_WhenSaleHappensEarly_SkipsWaitingAndCelebrates()
        {
            TutorialRunner tutorial = RunTutorialToPurchase();
            tutorial.Notify(TutorialTrigger.ItemSold);
            tutorial.Notify(TutorialTrigger.ItemPurchased);
            Assert.That(tutorial.Current.OnlyAfter, Is.EqualTo(TutorialTrigger.ItemSold));
        }

        [Test]
        public void Tutorial_WhenNothingSells_MovesOnWithoutCelebrating()
        {
            TutorialRunner tutorial = RunTutorialToPurchase();
            tutorial.Notify(TutorialTrigger.ItemPurchased);
            Assert.That(tutorial.Current.CompletesOn, Is.EqualTo(TutorialTrigger.ItemSold));
            for (float time = 0f; time < 61f; time += 1f) tutorial.Update(1f);
            Assert.That(tutorial.Current.OnlyAfter, Is.Null);
            Assert.That(tutorial.Current.Line.Speaker, Is.EqualTo(CompanionId.Telas));
        }

        [TestCase(null, null, 66f, true)]
        [TestCase(120f, 180f, 66f, true, Description = "Üstteki öğe karakteri oynatmaz")]
        [TestCase(740f, 800f, 66f, true, Description = "Sekme karakterin altındadır")]
        [TestCase(400f, 800f, 400f, true, Description = "Kısa pencerenin üstüne çıkar")]
        [TestCase(120f, 800f, 680f, false, Description = "Uzun pencerede yer yok")]
        public void Placement_NeverCoversTarget(float? top, float? bottom, float expectedInset, bool expectedRoom)
        {
            bool hasRoom = CompanionPlacement.TryGetBottomInset(800f, 66f, top, bottom, out float inset);
            Assert.That(hasRoom, Is.EqualTo(expectedRoom));
            Assert.That(inset, Is.EqualTo(expectedInset));
        }

        private static TutorialRunner RunTutorialToPurchase()
        {
            var stage = new CompanionStage();
            var tutorial = new TutorialRunner(stage, new MemoryProgress { NextStep = 1 });
            tutorial.Start();
            foreach (TutorialTrigger trigger in new[] { TutorialTrigger.SellSheetOpened, TutorialTrigger.ListingCreated, TutorialTrigger.MarketOpened })
                tutorial.Notify(trigger);
            Assert.That(tutorial.Current.CompletesOn, Is.EqualTo(TutorialTrigger.ItemPurchased));
            return tutorial;
        }

        private static IEnumerable<CompanionEvent> AllEvents() =>
            Enum.GetValues(typeof(CompanionEvent)).Cast<CompanionEvent>().Where(e => e != CompanionEvent.Poked);

        private static float SecondsToType(string text)
        {
            var typewriter = new Typewriter();
            typewriter.Start(text, 40f);
            float seconds = 0f;
            for (; !typewriter.IsComplete; seconds += Frame) typewriter.Update(Frame);
            return seconds;
        }

        private static void Run(CompanionStage stage, float seconds)
        {
            for (float time = 0f; time < seconds; time += Frame) stage.Update(Frame);
        }

        private sealed class MemoryProgress : ITutorialProgress
        {
            public int NextStep { get; set; }
        }
    }
}

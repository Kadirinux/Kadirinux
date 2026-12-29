using System;
using System.Collections.Generic;

namespace Yawa.Companions.Core
{
    /// <summary>Bir öğretici adımını bitiren oyuncu davranışı.</summary>
    public enum TutorialTrigger { Tap, ItemPlaced, PriceConfirmed, ItemSold, NewsOpened, ItemPurchased, StallNamed }

    public sealed class TutorialStep
    {
        public DialogueLine Line { get; }
        public TutorialTrigger CompletesOn { get; }

        /// <summary>Vurgulanacak arayüz öğesinin adı; ekranlar bu adı kullanan öğeyi aydınlatır.</summary>
        public string TargetName { get; }

        public TutorialStep(CompanionId speaker, Reaction reaction, string text, TutorialTrigger completesOn, string targetName = null,
            BubbleStyle style = BubbleStyle.Speech)
        {
            CompletesOn = completesOn;
            TargetName = targetName;
            Line = new DialogueLine(speaker, text, reaction, style, true, completesOn != TutorialTrigger.Tap);
        }
    }

    /// <summary>İlk üç dakikanın senaryosu: ilk satış, ilk haber, ilk kârlı bekleyiş.</summary>
    public static class TutorialScript
    {
        public static readonly IReadOnlyList<TutorialStep> FirstMinutes = new[]
        {
            new TutorialStep(CompanionId.Tombik, Reaction.Greet, "Selam ortak! Ben Tombik. Tezgâhı birlikte açalım.", TutorialTrigger.Tap),
            new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Şu elmayı tezgâha koy.", TutorialTrigger.ItemPlaced, "tutorial-item"),
            new TutorialStep(CompanionId.Tombik, Reaction.Think, "12 Yawa iyi fiyat. Asalım mı?", TutorialTrigger.PriceConfirmed, "tutorial-price"),
            new TutorialStep(CompanionId.Tombik, Reaction.PointUp, "Müşteri geliyor! Parayı sen al.", TutorialTrigger.ItemSold, "tutorial-customer"),
            new TutorialStep(CompanionId.Tombik, Reaction.Sell, "İlk satışın! 2 Yawa kâr ettin.", TutorialTrigger.Tap),
            new TutorialStep(CompanionId.Telas, Reaction.NewsDown, "Ben Telaş! Haber var, hemen aç!", TutorialTrigger.NewsOpened, "tutorial-news", BubbleStyle.Shout),
            new TutorialStep(CompanionId.Fiyaka, Reaction.Offer, "Fırınlar doldu, ekmek ucuzladı. Kap bir tane.", TutorialTrigger.ItemPurchased, "tutorial-buy"),
            new TutorialStep(CompanionId.Fiyaka, Reaction.PointDown, "Fiyat çıktı bile! Şimdi sat.", TutorialTrigger.ItemSold, "tutorial-sell"),
            new TutorialStep(CompanionId.Hesna, Reaction.FidgetGlasses, "Kârı deftere yazdım. Bu tezgâhın adı ne olsun?", TutorialTrigger.StallNamed, "tutorial-name"),
            new TutorialStep(CompanionId.Tombik, Reaction.Brand, "Artık bu çarşının esnafısın! Kolay gelsin.", TutorialTrigger.Tap, null, BubbleStyle.Shout)
        };
    }

    /// <summary>Öğreticide kalınan adımı saklar. Unity tarafında PlayerPrefs ile uygulanır.</summary>
    public interface ITutorialProgress
    {
        int NextStep { get; set; }
    }

    /// <summary>Öğreticiyi adım adım yürütür. Her an atlanabilir, yarıda kalırsa aynı adımdan sürer.</summary>
    public sealed class TutorialRunner
    {
        private readonly CompanionStage _stage;
        private readonly ITutorialProgress _progress;
        private readonly IReadOnlyList<TutorialStep> _steps;

        public TutorialStep Current { get; private set; }
        public bool IsRunning => Current != null;
        public int StepIndex => _progress.NextStep;
        public int StepCount => _steps.Count;

        /// <summary>Adım değiştiğinde çağrılır; öğretici bittiğinde ya da atlandığında null gelir.</summary>
        public event Action<TutorialStep> StepChanged;

        public TutorialRunner(CompanionStage stage, ITutorialProgress progress, IReadOnlyList<TutorialStep> steps = null)
        {
            _stage = stage ?? throw new ArgumentNullException(nameof(stage));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _steps = steps ?? TutorialScript.FirstMinutes;
            _stage.LineEnded += OnLineEnded;
        }

        public bool IsFinished => _progress.NextStep >= _steps.Count;

        public void Start()
        {
            if (IsRunning || IsFinished) return;
            _stage.IsTutorialActive = true;
            Enter(Math.Max(0, _progress.NextStep));
        }

        /// <summary>Ayarlardan yeniden izleme.</summary>
        public void Restart()
        {
            Stop();
            _progress.NextStep = 0;
            Start();
        }

        public void Skip()
        {
            if (!IsRunning) return;
            _progress.NextStep = _steps.Count;
            _stage.Dismiss();
            Stop();
        }

        /// <summary>Oyuncu bir iş yaptı. Beklenen işse sonraki adıma geçilir.</summary>
        public void Notify(TutorialTrigger trigger)
        {
            if (IsRunning && Current.CompletesOn == trigger && trigger != TutorialTrigger.Tap) Advance();
        }

        private void OnLineEnded(DialogueLine line)
        {
            if (IsRunning && ReferenceEquals(line, Current.Line) && Current.CompletesOn == TutorialTrigger.Tap) Advance();
        }

        private void Advance()
        {
            int next = _progress.NextStep + 1;
            _progress.NextStep = next;
            if (next < _steps.Count) Enter(next);
            else
            {
                _stage.Dismiss();
                Stop();
            }
        }

        private void Enter(int index)
        {
            Current = _steps[index];
            _stage.Say(Current.Line);
            StepChanged?.Invoke(Current);
        }

        private void Stop()
        {
            if (!IsRunning) return;
            Current = null;
            _stage.IsTutorialActive = false;
            StepChanged?.Invoke(null);
        }
    }
}

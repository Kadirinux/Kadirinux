using System;
using System.Collections.Generic;
using Yawa.Shared.Contracts;

namespace Yawa.Companions.Core
{
    /// <summary>Bir öğretici adımını bitiren oyuncu davranışı.</summary>
    public enum TutorialTrigger { Tap, SellSheetOpened, ListingCreated, MarketOpened, ItemPurchased, ItemSold, GoodsGiven }

    public sealed class TutorialStep
    {
        public DialogueLine Line { get; }
        public TutorialTrigger CompletesOn { get; }

        /// <summary>
        /// Işık tutulacak öğe adları, en içtekinden dışa doğru. Oyuncu pencereyi kapatır ya da başka
        /// sekmeye geçerse ışık bir öncekine döner ve yolu yeniden gösterir.
        /// </summary>
        public IReadOnlyList<string> Targets { get; }

        /// <summary>Doluysa bu olay yaşanmadan adım gösterilmez; olmamış bir şey kutlanmaz.</summary>
        public TutorialTrigger? OnlyAfter { get; }

        /// <summary>Sıfırdan büyükse adım bu kadar saniye sonra kendiliğinden geçilir.</summary>
        public float TimeoutSeconds { get; }

        public TutorialStep(CompanionId speaker, Reaction reaction, string text, TutorialTrigger completesOn, string[] targets = null,
            BubbleStyle style = BubbleStyle.Speech, TutorialTrigger? onlyAfter = null, float timeoutSeconds = 0f)
        {
            CompletesOn = completesOn;
            Targets = targets ?? Array.Empty<string>();
            OnlyAfter = onlyAfter;
            TimeoutSeconds = timeoutSeconds;
            Line = new DialogueLine(speaker, text, reaction, style, true, completesOn != TutorialTrigger.Tap);
        }
    }

    /// <summary>
    /// İlk dakikaların senaryosu: ilk ilan, ilk alım, ilk satış. Sözlerde rakam ve fiyat yönü geçmez,
    /// çünkü pazar canlıdır ve yazılan sayı o an yanlış olabilir.
    /// </summary>
    public static class TutorialScript
    {
        private const float MaxSaleWaitSeconds = 60f;

        public static readonly IReadOnlyList<TutorialStep> FirstMinutes = new[]
        {
            new TutorialStep(CompanionId.Tombik, Reaction.Greet, "Selam ortak! Ben Tombik. Tezgâhı birlikte açalım.", TutorialTrigger.Tap),
            new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Depomuzda mal var. Hadi, birini satalım!",
                TutorialTrigger.SellSheetOpened, new[] { TutorialTargets.SellButton, TutorialTargets.StorageTab }),
            new TutorialStep(CompanionId.Tombik, Reaction.Think, "Senin için bir fiyat yazdım. Tezgâha koyalım mı?",
                TutorialTrigger.ListingCreated, new[] { TutorialTargets.ListButton, TutorialTargets.SellButton, TutorialTargets.StorageTab }),
            new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Müşteri gelene kadar pazarı gezelim.",
                TutorialTrigger.MarketOpened, new[] { TutorialTargets.MarketTab }),
            new TutorialStep(CompanionId.Fiyaka, Reaction.Offer, "Ben Fiyaka! Toptancı ucuza verir. Bir şey kap, sonra satarsın.",
                TutorialTrigger.ItemPurchased, new[] { TutorialTargets.BuyButton, TutorialTargets.ProductCard, TutorialTargets.MarketTab }),
            new TutorialStep(CompanionId.Tombik, Reaction.Think, "Güzel mal! Şimdi ilk müşterimizi bekleyelim.",
                TutorialTrigger.ItemSold, timeoutSeconds: MaxSaleWaitSeconds),
            new TutorialStep(CompanionId.Tombik, Reaction.Sell, "İlk satışın! Para kasaya girdi, ortak.",
                TutorialTrigger.Tap, onlyAfter: TutorialTrigger.ItemSold),
            new TutorialStep(CompanionId.Telas, Reaction.Wave, "Ben Telaş! Haber gelince fiyatlar oynar, dükkâna bak!",
                TutorialTrigger.Tap, new[] { TutorialTargets.News, TutorialTargets.ShopTab }, BubbleStyle.Shout),
            new TutorialStep(CompanionId.Hesna, Reaction.FidgetGlasses, "Ben Hesna. Sezon bitince kasa sıfırlanır, koleksiyonun kalır.",
                TutorialTrigger.Tap),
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
        private readonly HashSet<TutorialTrigger> _happened = new HashSet<TutorialTrigger>();
        private float _stepTime;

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
            _happened.Clear();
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
            if (!IsRunning || trigger == TutorialTrigger.Tap) return;
            // İlk satış, oyuncu pazarı gezerken de olabilir; bekleme adımı bunu sonradan bilmeli.
            _happened.Add(trigger);
            if (Current.CompletesOn == trigger) Advance();
        }

        public void Update(float deltaTime)
        {
            if (!IsRunning || Current.TimeoutSeconds <= 0f) return;
            _stepTime += deltaTime;
            if (_stepTime >= Current.TimeoutSeconds) Advance();
        }

        private void OnLineEnded(DialogueLine line)
        {
            if (IsRunning && ReferenceEquals(line, Current.Line) && Current.CompletesOn == TutorialTrigger.Tap) Advance();
        }

        private void Advance()
        {
            int next = _progress.NextStep + 1;
            while (next < _steps.Count && IsPointless(_steps[next])) next++;
            _progress.NextStep = next;
            if (next < _steps.Count) Enter(next);
            else
            {
                _stage.Dismiss();
                Stop();
            }
        }

        /// <summary>Beklediği satış çoktan olduysa ya da dayandığı olay hiç olmadıysa adım atlanır.</summary>
        private bool IsPointless(TutorialStep step) =>
            (step.CompletesOn == TutorialTrigger.ItemSold && _happened.Contains(TutorialTrigger.ItemSold))
            || (step.OnlyAfter.HasValue && !_happened.Contains(step.OnlyAfter.Value));

        private void Enter(int index)
        {
            _stepTime = 0f;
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

using System;
using System.Collections.Generic;

namespace Yawa.Companions.Core
{
    /// <summary>Sahnelenecek tek bir balon.</summary>
    public sealed class DialogueLine
    {
        public CompanionId Speaker { get; }
        public string Text { get; }
        public Reaction Reaction { get; }
        public BubbleStyle Style { get; }

        /// <summary>true ise süreyle kapanmaz; dokunuş ya da oyuncunun istenen işi yapması gerekir.</summary>
        public bool Waits { get; }

        /// <summary>true ise dokunuş kapatmaz, yalnızca yazıyı tamamlar (öğreticide eylem beklerken).</summary>
        public bool NeedsAction { get; }

        public DialogueLine(CompanionId speaker, string text, Reaction reaction, BubbleStyle style = BubbleStyle.Speech,
            bool waits = false, bool needsAction = false)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Balon metni boş olamaz.", nameof(text));
            Speaker = speaker;
            Text = text;
            Reaction = reaction;
            Style = style;
            Waits = waits || needsAction;
            NeedsAction = needsAction;
        }
    }

    /// <summary>
    /// Sahnenin yönetmeni: kimin göründüğüne, ne zaman konuştuğuna ve balonun ne zaman açılıp
    /// kapandığına karar verir. Unity'den bağımsızdır; görünüm yalnızca sonucu çizer.
    /// </summary>
    public sealed class CompanionStage
    {
        public const int MaxChatterPerSession = 3;
        public const float ChatterGapSeconds = 60f;
        public const float AnswerGapSeconds = 40f;
        private const int AlwaysSpokenAnswers = 2;
        private const float LeaveSeconds = 0.42f;
        private const float EnterSeconds = 0.5f;
        private const float SpeechDelay = 0.16f;
        private const float OpenSeconds = 0.22f;
        private const float CloseSeconds = 0.14f;
        private const float MinReadSeconds = 1.8f;
        private const float ReadLettersPerSecond = 19f;
        private const int MaxQueued = 3;
        private const float FocusSeconds = 0.26f;
        private const float FocusHoldSeconds = 1.2f;
        private const float LiftFallSeconds = 0.14f;
        private const float MaxLift = 220f;

        private enum Phase { Hidden, Leaving, Entering, Resting }

        private readonly CompanionAnimator[] _animators = new CompanionAnimator[CharacterDefinition.Count];
        private readonly CharacterArtist[] _artists = new CharacterArtist[CharacterDefinition.Count];
        private readonly Queue<DialogueLine> _queue = new Queue<DialogueLine>();
        private readonly Dictionary<CompanionEvent, int> _raised = new Dictionary<CompanionEvent, int>();
        private readonly Dictionary<CompanionEvent, float> _lastSpoken = new Dictionary<CompanionEvent, float>();
        private readonly Typewriter _typewriter = new Typewriter();

        private Phase _phase = Phase.Hidden;
        private float _phaseTime;
        private CompanionId _next;
        private DialogueLine _pending;
        private float _speechDelay;
        private float _readTime;
        private float _bubbleTime;
        private bool _isClosing;
        private float _time;
        private float _lastChatter = -ChatterGapSeconds;
        private int _chatterCount;
        private float _focusUntil;

        public CompanionId Active { get; private set; } = CompanionId.Tombik;
        public bool IsVisible => _phase != Phase.Hidden;
        public DialogueLine Line { get; private set; }
        public int VisibleLetters => _typewriter.VisibleCount;
        public bool IsTyping => Line != null && !_typewriter.IsComplete;
        public bool HasBubble => Line != null;
        public bool ShowsNext => Line != null && !IsTyping && !Line.NeedsAction && !_isClosing;
        public float Time => _time;

        /// <summary>Balonun açılma oranı (0-1). Taşma payı eğriyle görünümde eklenir.</summary>
        public float BubbleOpen => Line == null ? 0f : _isClosing ? 1f - Maths.Clamp(_bubbleTime / CloseSeconds) : Maths.Clamp(_bubbleTime / OpenSeconds);

        /// <summary>Balon ölçeği: 0,92'den açılır, hafifçe taşar ve oturur.</summary>
        public float BubbleScale => Line == null ? 0f : _isClosing ? Maths.Lerp(0.92f, 1f, BubbleOpen) : Maths.Lerp(0.92f, 1f, Maths.OutBack(BubbleOpen));

        /// <summary>Öğretici sürerken olaylar yalnızca hareketle karşılanır, söz öğreticinindir.</summary>
        public bool IsTutorialActive { get; set; }

        public CompanionAnimator Animator => _animators[(int)Active];
        public CharacterArtist Artist => _artists[(int)Active];
        public CharacterDefinition Definition => CharacterDefinition.Get(Active);

        public bool ReducedMotion
        {
            set
            {
                foreach (CompanionAnimator animator in _animators) animator.ReducedMotion = value;
            }
        }

        /// <summary>0 dinlenirken küçük, 1 konuşur ya da tepki verirken büyük; ekranı gereksiz yere kaplamaz.</summary>
        public float Focus { get; private set; }

        /// <summary>Zıplayan ya da kolunu kaldıran karakterin balonu yukarı itme payı (karakter birimi).</summary>
        public float BubbleLift { get; private set; }

        public event Action<DialogueLine> LineStarted;
        public event Action<DialogueLine> LineEnded;

        public CompanionStage()
        {
            for (int i = 0; i < _animators.Length; i++)
            {
                _animators[i] = new CompanionAnimator(CharacterDefinition.Get((CompanionId)i));
                _artists[i] = CharacterArtist.Create((CompanionId)i);
            }
        }

        // ---------------------------------------------------------------- dışarıdan komutlar

        public void Show(CompanionId id)
        {
            if (_phase != Phase.Hidden && Active == id && _phase != Phase.Leaving) return;
            _next = id;
            if (_phase == Phase.Hidden) Enter();
            else if (_phase != Phase.Leaving)
            {
                SetPhase(Phase.Leaving);
                Animator.Play(Reaction.Leave);
            }
        }

        /// <summary>Oyun olayını karşılar. Hareket her zaman oynar; söz hakkını olayın türü belirler.</summary>
        public void Raise(CompanionEvent companionEvent, EventDetails details = null)
        {
            details ??= EventDetails.None;
            if (companionEvent == CompanionEvent.Poked)
            {
                Poke();
                return;
            }

            EventRule rule = DialogueLibrary.Get(companionEvent);
            _raised.TryGetValue(companionEvent, out int count);
            _raised[companionEvent] = count + 1;
            string text = IsTutorialActive || !MaySpeak(companionEvent, rule, count) ? null : PickLine(rule.Lines, details, count);
            if (text == null)
            {
                ReactSilently(rule);
                return;
            }

            _lastSpoken[companionEvent] = _time;
            if (rule.Kind == SpeechKind.Chatter)
            {
                _lastChatter = _time;
                _chatterCount++;
            }

            var line = new DialogueLine(rule.Speaker, text, rule.Reaction, rule.Style);
            // Gevezelik kimsenin sözünü kesmez; cevap ve açıklamalar süren gevezeliğin yerini alır.
            if (rule.Kind == SpeechKind.Chatter) Enqueue(line);
            else Interrupt(line);
            if (rule.FollowUp != null && DialogueLibrary.TryFormat(rule.FollowUp, details, out string followUp))
                Enqueue(new DialogueLine(rule.Speaker, followUp, Reaction.Think, rule.Style));
        }

        /// <summary>Sözsüz tepki; konuşma sürerken yok sayılır.</summary>
        public void React(Reaction reaction)
        {
            if (_phase != Phase.Resting || Line != null || _pending != null) return;
            _focusUntil = _time + ClipLibrary.Get(reaction).Duration + FocusHoldSeconds;
            Animator.Play(reaction);
        }

        /// <summary>Öğretici ve özel sahneler için: sırayı boşaltıp bu balonu hemen gösterir.</summary>
        public void Say(DialogueLine line)
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            Interrupt(line);
        }

        /// <summary>İlk dokunuş yazıyı tamamlar, ikincisi ilerletir. Dokunuş kullanıldıysa true döner.</summary>
        public bool Tap()
        {
            Animator.NotifyActivity();
            if (Line == null || _isClosing) return false;
            if (IsTyping)
            {
                _typewriter.Complete();
                return true;
            }

            if (Line.NeedsAction) return false;
            CloseBubble();
            return true;
        }

        /// <summary>Oyuncu ekranda başka bir şeye dokundu; karakter uyanır ve oraya bakar.</summary>
        public void NotifyActivity(float lookX, float lookY)
        {
            Animator.NotifyActivity();
            Animator.LookAt(lookX, lookY);
        }

        public void Dismiss()
        {
            _queue.Clear();
            _pending = null;
            if (Line != null) CloseBubble();
        }

        // ---------------------------------------------------------------- zaman

        public void Update(float deltaTime)
        {
            deltaTime = Maths.Clamp(deltaTime, 0f, 0.1f);
            _time += deltaTime;
            _phaseTime += deltaTime;
            AdvancePhase();
            AdvanceSpeech(deltaTime);
            AdvanceLift(deltaTime);
            AdvanceFocus(deltaTime);
            Animator.Speech = Line != null && !_isClosing ? _typewriter.Mouth : default;
            Animator.Update(deltaTime);
        }

        public void Draw(Painter painter)
        {
            if (_phase != Phase.Hidden) Artist.Draw(painter, Animator);
        }

        private void AdvanceFocus(float deltaTime)
        {
            if (Line != null || _pending != null || _queue.Count > 0 || _phase == Phase.Entering) _focusUntil = _time + FocusHoldSeconds;
            float step = deltaTime / FocusSeconds;
            Focus = Maths.Clamp(Focus + (_time < _focusUntil ? step : -step));
        }

        private void AdvanceLift(float deltaTime)
        {
            float target = Maths.Clamp(Artist.DrawnHeight - Artist.Height, 0f, MaxLift);
            // Yükselirken başın gerisinde kalırsa yüzü örter; bu yüzden doğrudan izler, inerken yumuşakça oturur.
            BubbleLift = target > BubbleLift ? target : Maths.Lerp(BubbleLift, target, 1f - (float)Math.Exp(-deltaTime / LiftFallSeconds));
        }

        private void AdvancePhase()
        {
            if (_phase == Phase.Leaving && _phaseTime >= LeaveSeconds) Enter();
            else if (_phase == Phase.Entering && _phaseTime >= EnterSeconds) SetPhase(Phase.Resting);
        }

        private void Enter()
        {
            Active = _next;
            SetPhase(Phase.Entering);
            Animator.Play(Reaction.Appear);
            Animator.SnapToClip();
        }

        private void SetPhase(Phase phase)
        {
            _phase = phase;
            _phaseTime = 0f;
        }

        private void AdvanceSpeech(float deltaTime)
        {
            if (Line != null)
            {
                _bubbleTime += deltaTime;
                if (_isClosing)
                {
                    if (_bubbleTime >= CloseSeconds) EndLine();
                    return;
                }

                _typewriter.Update(deltaTime);
                if (IsTyping || Line.Waits) return;
                _readTime -= deltaTime;
                if (_readTime <= 0f) CloseBubble();
                return;
            }

            if (_pending == null && _queue.Count > 0) Prepare(_queue.Dequeue());
            if (_pending == null || _phase != Phase.Resting || Active != _pending.Speaker) return;
            if (_speechDelay < 0f)
            {
                // Hareket sözden biraz önce başlar; göz önce karaktere, sonra balona gider.
                Animator.Play(_pending.Reaction);
                _speechDelay = 0f;
            }

            _speechDelay += deltaTime;
            if (_speechDelay >= SpeechDelay) BeginLine();
        }

        private void Prepare(DialogueLine line)
        {
            _pending = line;
            _speechDelay = -1f;
            Show(line.Speaker);
        }

        private void BeginLine()
        {
            Line = _pending;
            _pending = null;
            _isClosing = false;
            _bubbleTime = 0f;
            _readTime = Math.Max(MinReadSeconds, Line.Text.Length / ReadLettersPerSecond);
            _typewriter.Start(Line.Text, CharacterDefinition.Get(Line.Speaker).LettersPerSecond);
            LineStarted?.Invoke(Line);
        }

        private void CloseBubble()
        {
            if (_isClosing) return;
            _isClosing = true;
            _bubbleTime = 0f;
        }

        private void EndLine()
        {
            DialogueLine ended = Line;
            Line = null;
            _isClosing = false;
            // İşaret etme gibi döngülü pozlar balonla birlikte biter.
            if (Animator.IsLooping) Animator.Rest();
            LineEnded?.Invoke(ended);
        }

        // ---------------------------------------------------------------- söz hakkı

        private bool MaySpeak(CompanionEvent companionEvent, EventRule rule, int count)
        {
            switch (rule.Kind)
            {
                case SpeechKind.Explain:
                    return true;
                case SpeechKind.Chatter:
                    return _chatterCount < MaxChatterPerSession && _time - _lastChatter >= ChatterGapSeconds;
                default:
                    return count < AlwaysSpokenAnswers || !_lastSpoken.TryGetValue(companionEvent, out float last)
                                                       || _time - last >= AnswerGapSeconds;
            }
        }

        private void ReactSilently(EventRule rule)
        {
            React(SilentReaction(rule));
        }

        /// <summary>Sözü söylemeyen karakter başkasının işini taklit etmez; genel bir sevinç ya da üzüntü gösterir.</summary>
        private Reaction SilentReaction(EventRule rule)
        {
            if (rule.Speaker == Active) return rule.Reaction;
            switch (rule.Reaction)
            {
                case Reaction.NewsDown:
                case Reaction.Tax: return Reaction.Shrug;
                case Reaction.NewsUp:
                case Reaction.Offer: return Reaction.Wave;
                default: return rule.Reaction;
            }
        }

        private void Poke()
        {
            if (!IsVisible) return;
            Animator.NotifyActivity();
            if (_phase != Phase.Resting || Line != null || _pending != null) return;
            _raised.TryGetValue(CompanionEvent.Poked, out int count);
            _raised[CompanionEvent.Poked] = count + 1;
            IReadOnlyList<string> lines = DialogueLibrary.GetPokeLines(Active);
            // Her dokunuşta konuşursa bıktırır: söz üç dokunuşta bir.
            if (count % 3 == 0 && !IsTutorialActive) Enqueue(new DialogueLine(Active, lines[count / 3 % lines.Count], Reaction.Poke));
            else React(Reaction.Poke);
        }

        /// <summary>Sıradaki söz kalıbını seçer; değeri eksik olan kalıplar atlanır, aynı söz peş peşe gelmez.</summary>
        private static string PickLine(IReadOnlyList<string> lines, EventDetails details, int count)
        {
            for (int i = 0; i < lines.Count; i++)
                if (DialogueLibrary.TryFormat(lines[(count + i) % lines.Count], details, out string text)) return text;
            return null;
        }

        private void Enqueue(DialogueLine line)
        {
            if (_queue.Count < MaxQueued) _queue.Enqueue(line);
        }

        private void Interrupt(DialogueLine line)
        {
            _queue.Clear();
            _pending = null;
            if (Line != null) CloseBubble();
            _queue.Enqueue(line);
        }
    }
}

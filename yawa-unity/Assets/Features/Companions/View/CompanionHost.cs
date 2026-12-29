using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Companions.Core;
using Yawa.Core.Events;

namespace Yawa.Companions
{
    /// <summary>
    /// Eşlikçinin uygulamaya tek giriş noktası. Kabuk bunu companion-layer öğesine ekler:
    /// <code>companionLayer.Add(new CompanionHost());</code>
    /// GameEvents'i kendisi dinler; ayrıntılı olaylar için <see cref="Raise"/> çağrılır.
    /// </summary>
    public sealed class CompanionHost : VisualElement
    {
        private const string WelcomeScreenId = "welcome";
        private readonly CompanionView view;
        private readonly TutorialSpotlight spotlight;
        private bool hasGreeted;

        public CompanionStage Stage { get; } = new CompanionStage();
        public TutorialRunner Tutorial { get; }

        public CompanionHost()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("companion");
            // Stiller CompanionView ile birlikte yüklenir ama spotlight kardeş öğe olduğundan burada da gerekir.
            var sheet = Resources.Load<StyleSheet>("YawaCompanions");
            if (sheet != null) styleSheets.Add(sheet);

            Tutorial = new TutorialRunner(Stage, new SavedTutorialProgress());
            spotlight = new TutorialSpotlight(Tutorial.Skip);
            view = new CompanionView(Stage);
            Add(spotlight);
            Add(view);
            Tutorial.StepChanged += spotlight.Show;
            RegisterCallback<AttachToPanelEvent>(_ => GameEvents.Raised += OnGameEvent);
            RegisterCallback<DetachFromPanelEvent>(_ => GameEvents.Raised -= OnGameEvent);
        }

        /// <summary>Alt sekme çubuğunun yüksekliği değişirse kabuk buraya yazar.</summary>
        public float BottomInset
        {
            set => view.BottomInset = value;
        }

        public bool ReducedMotion
        {
            set => Stage.ReducedMotion = value;
        }

        public void Raise(CompanionEvent companionEvent, EventDetails details = null) => Stage.Raise(companionEvent, details);

        private void OnGameEvent(GameEventData data)
        {
            switch (data.Kind)
            {
                case GameEventKind.ScreenChanged:
                    OnScreenChanged(data.Subject);
                    break;
                case GameEventKind.ItemPurchased:
                    // Subject ürün kimliğidir, oyuncuya gösterilmez; adı bilinen yer Raise ile ayrıntı verebilir.
                    Raise(CompanionEvent.Purchased);
                    Tutorial.Notify(TutorialTrigger.ItemPurchased);
                    break;
                case GameEventKind.ListingCreated:
                    Raise(CompanionEvent.Listed);
                    Tutorial.Notify(TutorialTrigger.PriceConfirmed);
                    break;
                case GameEventKind.BrandCreated:
                    Raise(CompanionEvent.BrandCreated, new EventDetails().With(Slot.Brand, data.Subject));
                    Tutorial.Notify(TutorialTrigger.StallNamed);
                    break;
                case GameEventKind.PlayerFollowed:
                    Raise(CompanionEvent.FollowedSomeone);
                    break;
                case GameEventKind.ItemSold:
                    Raise(CompanionEvent.Sold);
                    Tutorial.Notify(TutorialTrigger.ItemSold);
                    break;
                case GameEventKind.OrderCompleted:
                    Raise(CompanionEvent.OrderCompleted);
                    break;
                case GameEventKind.RoyaltyReceived:
                    Raise(CompanionEvent.RoyaltyReceived);
                    break;
                case GameEventKind.TaxPaid:
                    Raise(CompanionEvent.Tax);
                    break;
                case GameEventKind.AidReceived:
                    Raise(CompanionEvent.AidReceived);
                    break;
                case GameEventKind.NewsPublished:
                    // Haberin yönü olayda yok; ok işaretli tepkiler yanıltmasın diye yönsüz haber kullanılır.
                    Raise(CompanionEvent.News);
                    break;
                case GameEventKind.SeasonEnded:
                    Raise(CompanionEvent.SeasonEnded);
                    break;
                case GameEventKind.LossTaken:
                    Raise(CompanionEvent.SmallLoss);
                    Tutorial.Notify(TutorialTrigger.ItemSold);
                    break;
                case GameEventKind.ActionRejected:
                    // Nedeni bildirim zaten yazıyor; eşlikçi yalnızca başını sallar.
                    Stage.React(Reaction.Reject);
                    break;
            }
        }

        private void OnScreenChanged(string screenId)
        {
            if (hasGreeted || string.Equals(screenId, WelcomeScreenId, System.StringComparison.OrdinalIgnoreCase)) return;
            hasGreeted = true;
            Raise(CompanionEvent.Welcome);
        }

        private sealed class SavedTutorialProgress : ITutorialProgress
        {
            private const string Key = "yawa.tutorial.next-step";

            public int NextStep
            {
                get => PlayerPrefs.GetInt(Key, 0);
                set
                {
                    PlayerPrefs.SetInt(Key, value);
                    PlayerPrefs.Save();
                }
            }
        }
    }
}

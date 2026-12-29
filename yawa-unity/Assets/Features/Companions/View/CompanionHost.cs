using System;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Companions.Core;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;

namespace Yawa.Companions
{
    /// <summary>
    /// Eşlikçinin uygulamaya tek giriş noktası. Kabuk bunu eşlikçi katmanına ekler, açık pencereyi ve
    /// sekme çubuğunun boyunu bildirir. Oyuncunun yaptıklarını GameEvents'ten, kendiliğinden olanları
    /// oturumun haberlerinden dinler.
    /// </summary>
    public sealed class CompanionHost : VisualElement
    {
        private const long LayoutMs = 33;
        private const int QuietHoursBeforeTip = 9;
        private const float MaxFrameSeconds = 0.25f;

        private readonly IGameSession session;
        private readonly CompanionView view;
        private readonly TutorialSpotlight spotlight;
        private double lastLayoutTime;
        private int quietHours;
        private bool wasShowcaseOpen;

        public CompanionStage Stage { get; } = new CompanionStage();
        public TutorialRunner Tutorial { get; }

        /// <summary>Alttan açılan pencerenin gövdesi; kapalıysa null.</summary>
        public VisualElement OpenSheet { get; set; }

        /// <summary>Sekme çubuğu gizliyse sıfır.</summary>
        public float TabBarHeight { get; set; }

        public CompanionHost(IGameSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            wasShowcaseOpen = session.Current.Season.IsShowcaseOpen;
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
            schedule.Execute(UpdateLayout).Every(LayoutMs);
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                lastLayoutTime = Time.realtimeSinceStartupAsDouble;
                GameEvents.Raised += OnGameEvent;
                session.NoticeRaised += OnNotice;
                session.SocialRaised += OnSocialNotice;
                session.Changed += OnSessionChanged;
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                GameEvents.Raised -= OnGameEvent;
                session.NoticeRaised -= OnNotice;
                session.SocialRaised -= OnSocialNotice;
                session.Changed -= OnSessionChanged;
            });
        }

        public bool ReducedMotion
        {
            set => Stage.ReducedMotion = value;
        }

        /// <summary>Oyuncu dükkânı ilk kez açtı.</summary>
        public void StartNewGame() => Tutorial.Restart();

        /// <summary>Kayıtlı oyun açıldı: yarım kalan öğretici sürer, bittiyse karşılama yapılır.</summary>
        public void ContinueGame()
        {
            if (Tutorial.IsFinished) Raise(CompanionEvent.Welcome);
            else Tutorial.Start();
        }

        public void Raise(CompanionEvent companionEvent, EventDetails details = null)
        {
            quietHours = 0;
            Stage.Raise(companionEvent, details);
        }

        /// <summary>
        /// Eşlikçi dokunulacak öğeyi örtmez. Öğretici dışında açık pencerede bekler, çünkü pencere
        /// ekranın çoğunu kaplar ve oyuncu orada fiyat yazıyordur.
        /// </summary>
        private void UpdateLayout()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            // Uygulama arka plandayken geçen süre öğretici adımını tüketmesin.
            Tutorial.Update(Mathf.Min((float)(now - lastLayoutTime), MaxFrameSeconds));
            lastLayoutTime = now;

            view.IsSuspended = OpenSheet != null && !Tutorial.IsRunning;
            float height = layout.height;
            if (float.IsNaN(height) || height <= 0f) return;
            float? top = null, bottom = null;
            if (OpenSheet != null)
            {
                Rect sheet = this.WorldToLocal(OpenSheet.worldBound);
                top = sheet.yMin;
                bottom = sheet.yMax;
            }
            else if (spotlight.Hole.HasValue)
            {
                top = spotlight.Hole.Value.yMin;
                bottom = spotlight.Hole.Value.yMax;
            }

            float defaultInset = float.IsNaN(TabBarHeight) ? 0f : TabBarHeight;
            bool hasRoom = CompanionPlacement.TryGetBottomInset(height, defaultInset, top, bottom, out float inset);
            view.IsConcealed = !hasRoom;
            if (hasRoom && !Mathf.Approximately(view.BottomInset, inset)) view.BottomInset = inset;
        }

        /// <summary>Oyuncunun kendi yaptıkları. Kendiliğinden olanlar da bu yoldan geçer ama <see cref="OnNotice"/> karşılar.</summary>
        private void OnGameEvent(GameEventData data)
        {
            switch (data.Kind)
            {
                case GameEventKind.ScreenChanged:
                    if (data.Subject == ScreenIds.Market) Tutorial.Notify(TutorialTrigger.MarketOpened);
                    break;
                case GameEventKind.SellSheetOpened:
                    Tutorial.Notify(TutorialTrigger.SellSheetOpened);
                    break;
                case GameEventKind.ItemPurchased:
                    Raise(CompanionEvent.Purchased, CompanionCues.ForProduct(session.Current, data.Subject));
                    Tutorial.Notify(TutorialTrigger.ItemPurchased);
                    break;
                case GameEventKind.ListingCreated:
                    CompanionEvent listingEvent = CompanionCues.FromListing(session, data.Subject, out EventDetails listing);
                    Raise(listingEvent, listing);
                    Tutorial.Notify(TutorialTrigger.ListingCreated);
                    break;
                case GameEventKind.OrderCompleted:
                    Raise(CompanionEvent.OrderCompleted);
                    break;
                case GameEventKind.BrandCreated:
                    Raise(CompanionEvent.BrandCreated, new EventDetails().With(Slot.Brand, data.Subject));
                    break;
                case GameEventKind.PlayerFollowed:
                    Raise(CompanionEvent.FollowedSomeone);
                    break;
                case GameEventKind.ActionRejected:
                    // Nedeni bildirim zaten yazıyor; eşlikçi yalnızca başını sallar.
                    Stage.React(Reaction.Reject);
                    break;
            }
        }

        private void OnNotice(SessionNotice notice)
        {
            CompanionEvent companionEvent = CompanionCues.FromNotice(notice, session.Current, out EventDetails details);
            Raise(companionEvent, details);
            if (notice.Kind == SessionNoticeKind.SoldWithProfit || notice.Kind == SessionNoticeKind.SoldWithLoss)
                Tutorial.Notify(TutorialTrigger.ItemSold);
        }

        /// <summary>Teklifi eşlikçi söyler; kabul, ret ve yorumu üstteki kısa mesaj anlatır.</summary>
        private void OnSocialNotice(SocialNotice notice)
        {
            if (notice.Kind == SocialNoticeKind.OfferReceived)
                Raise(CompanionEvent.OfferReceived, CompanionCues.ForOffer(notice, session.Current));
        }

        private void OnSessionChanged()
        {
            SeasonView season = session.Current.Season;
            if (season.IsShowcaseOpen && !wasShowcaseOpen)
                Raise(CompanionEvent.SeasonEnding, new EventDetails().With(Slot.Days, Math.Ceiling(season.Remaining.TotalDays)));
            else if (++quietHours >= QuietHoursBeforeTip) Raise(CompanionEvent.IdleTip);
            wasShowcaseOpen = season.IsShowcaseOpen;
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

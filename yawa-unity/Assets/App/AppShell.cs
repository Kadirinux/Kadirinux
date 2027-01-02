using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Companions;
using Yawa.Core.Events;
using Yawa.Core.Settings;
using Yawa.Core.UI;
using Yawa.Features.Market;
using Yawa.Features.Season;
using Yawa.Features.Settings;
using Yawa.Features.Shop;
using Yawa.Features.Storage;
using Yawa.Features.Welcome;
using Yawa.Feedback;
using Yawa.Feedback.Core;
using Yawa.Shared.Contracts;

namespace Yawa.App
{
    /// <summary>Ekranları, alt sekmeleri, pencereyi ve bildirimleri bir arada tutan kabuk.</summary>
    public sealed class AppShell : VisualElement, IScreenHost
    {
        /// <summary>Eşlikçi karakter bu katmana eklenir; boş yerleri dokunmaları geçirir.</summary>
        public const string CompanionLayerName = "companion-layer";

        private const string SelectedTabClass = "tab--selected";
        private const string VisibleToastClass = "toast--visible";
        private const string EnteringScreenClass = "screen--entering";
        private const string CalmClass = "app--calm";
        private const long EnterDelayMs = 20;
        private const long ToastDurationMs = 2400;
        private const int MaxWaitingMessages = 3;

        private readonly SafeAreaElement safeArea = new SafeAreaElement();
        private readonly VisualElement screenArea = new VisualElement().WithClass("screen");
        private readonly VisualElement tabBar = new VisualElement().WithClass("tab-bar");
        private readonly BottomSheet sheet = new BottomSheet();
        private readonly CompanionHost companions;
        private readonly TopBar topBar;
        private readonly Label toast = Ui.Text(string.Empty, "toast", "strong");
        private readonly Dictionary<string, GameScreen> screens = new Dictionary<string, GameScreen>();
        private readonly Dictionary<string, Button> tabs = new Dictionary<string, Button>();
        private readonly IVisualElementScheduledItem toastTimer;
        private GameScreen? activeScreen;
        private readonly Queue<(string Message, bool IsError)> waitingMessages = new Queue<(string Message, bool IsError)>();
        private bool isActionRunning;
        private bool wasPointerHeld;
        private bool isRefreshWaiting;

        public AppShell(IGameSession session, string startScreenId)
        {
            Session = session;
            AddToClassList("app");

            AddScreen(new WelcomeScreen(StartNewGame));
            AddTab(new ShopScreen(this, () => OpenSheet(new SettingsSheet())), "Dükkân", TutorialTargets.ShopTab);
            AddTab(new MarketScreen(this), "Pazar", TutorialTargets.MarketTab);
            AddTab(new StorageScreen(this), "Depo", TutorialTargets.StorageTab);
            AddTab(new SeasonScreen(this), "Sezon");

            var companionLayer = new VisualElement
            {
                name = CompanionLayerName,
                pickingMode = PickingMode.Ignore,
            };
            companions = new CompanionHost(session);
            companionLayer.Add(companions);

            // Efektler en üsttedir: para, pencerenin ve bildirimin üstünden keseye uçar.
            topBar = new TopBar(session.Current);
            var feedback = new FeedbackHost(session, this);
            feedback.Bind(FeedbackTarget.Purse, topBar.Purse);
            feedback.Bind(FeedbackTarget.Followers, topBar.Followers);
            feedback.Bind(FeedbackTarget.ShopTab, tabs[ScreenIds.Shop]);
            feedback.Bind(FeedbackTarget.StorageTab, tabs[ScreenIds.Storage]);
            feedback.Bind(FeedbackTarget.Screen, screenArea);
            toast.pickingMode = PickingMode.Ignore;
            var overlay = new VisualElement { pickingMode = PickingMode.Ignore };
            overlay.WithClass("fill-layer").WithChildren(sheet, companionLayer.WithClass("fill-layer"), toast, feedback);

            var body = new VisualElement().WithClass("screen").WithChildren(topBar, screenArea, tabBar, overlay);
            safeArea.Add(body);
            Add(safeArea);

            toastTimer = toast.schedule.Execute(ShowNextMessage);
            toastTimer.Pause();
            sheet.Closed += Refresh;

            // Kabuk paneldeyken dinler; yeniden kurulduğunda eski kabuk oturuma bağlı kalmaz.
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                Session.Changed += OnSessionChanged;
                Session.NoticeRaised += OnNotice;
                Session.SocialRaised += OnSocialNotice;
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                Session.Changed -= OnSessionChanged;
                Session.NoticeRaised -= OnNotice;
                Session.SocialRaised -= OnSocialNotice;
            });
            ShowScreen(startScreenId);
            if (IsPlaying)
            {
                companions.ContinueGame();
            }
        }

        public event Action? Refreshed;

        public IGameSession Session { get; }

        public void ShowScreen(string screenId)
        {
            if (!screens.TryGetValue(screenId, out GameScreen? screen))
            {
                Debug.LogError($"Bilinmeyen ekran: {screenId}");
                return;
            }

            sheet.Close();
            if (activeScreen != null && activeScreen != screen)
            {
                screen.AddToClassList(EnteringScreenClass);
                screen.schedule.Execute(() => screen.RemoveFromClassList(EnteringScreenClass)).StartingIn(EnterDelayMs);
            }

            activeScreen = screen;
            screenArea.Clear();
            screenArea.Add(screen);
            screen.Refresh(Session.Current);
            DisplayStyle barDisplay = screenId == ScreenIds.Welcome ? DisplayStyle.None : DisplayStyle.Flex;
            tabBar.style.display = barDisplay;
            topBar.style.display = barDisplay;
            foreach (KeyValuePair<string, Button> tab in tabs)
            {
                tab.Value.EnableInClassList(SelectedTabClass, tab.Key == screenId);
            }

            GameEvents.Raise(new GameEventData(GameEventKind.ScreenChanged, screenId));
        }

        /// <summary>Oyuncu karşılama ekranını geçti mi?</summary>
        public bool IsPlaying => activeScreen != null && activeScreen.ScreenId != ScreenIds.Welcome;

        public void OpenSheet(VisualElement content) => sheet.Open(content);

        public void CloseSheet() => sheet.Close();

        public async void RunAction(Func<Task<ActionResult>> action, GameEventData successEvent, Action? onSuccess = null)
        {
            if (isActionRunning)
            {
                return;
            }

            isActionRunning = true;
            try
            {
                ActionResult result = await action();
                ShowMessage(result.Message, !result.IsSuccess);
                if (result.IsSuccess)
                {
                    onSuccess?.Invoke();
                    GameEvents.Raise(new GameEventData(successEvent.Kind, successEvent.Subject, result.Message));
                }
                else
                {
                    GameEvents.Raise(new GameEventData(GameEventKind.ActionRejected, successEvent.Subject, result.Message));
                }
            }
            catch (Exception exception)
            {
                // async void içinden kaçan hata yakalanamaz; burada loglanıp oyuncuya sade mesaj verilir.
                Debug.LogException(exception);
                ShowMessage("Bir şeyler ters gitti, tekrar dene.", true);
            }
            finally
            {
                isActionRunning = false;
            }
        }

        /// <summary>Oyuncunun kendi işleminin sonucu bekletilmez, ekrandaki bildirimin yerine geçer.</summary>
        public void ShowMessage(string message, bool isError)
        {
            toast.text = message;
            toast.EnableInClassList("toast--error", isError);
            toast.AddToClassList(VisibleToastClass);
            toastTimer.ExecuteLater(ToastDurationMs);
        }

        /// <summary>
        /// Her karede çağrılır. Pazar oyuncu düğmeye basarken de değişir; ekran o an yeniden
        /// kurulursa dokunuş boşa gider. Bu yüzden yenileme, parmak kalktıktan bir kare sonraya
        /// kalır. Parmak durumu dışarıdan gelir, çünkü dokunuşu yakalayan düğme olayı kabuğa iletmeyebilir.
        /// </summary>
        public void UpdateFrame(bool isPointerHeld)
        {
            safeArea.Apply();
            companions.OpenSheet = sheet.IsOpen ? sheet.Panel : null;
            companions.TabBarHeight = tabBar.layout.height;
            companions.ReducedMotion = GamePreferences.IsMotionReduced;
            EnableInClassList(CalmClass, GamePreferences.IsMotionReduced);
            bool canRefresh = !isPointerHeld && !wasPointerHeld;
            wasPointerHeld = isPointerHeld;
            if (isRefreshWaiting && canRefresh)
            {
                Refresh();
            }
        }

        /// <returns>Geri tuşu uygulama içinde karşılandıysa true.</returns>
        public bool HandleBack()
        {
            if (sheet.IsOpen)
            {
                sheet.Close();
                return true;
            }

            if (activeScreen == null || activeScreen.ScreenId == ScreenIds.Welcome || activeScreen.ScreenId == ScreenIds.Shop)
            {
                return false;
            }

            ShowScreen(ScreenIds.Shop);
            return true;
        }

        private void StartNewGame()
        {
            ShowScreen(ScreenIds.Shop);
            companions.StartNewGame();
        }

        private void OnSessionChanged() => isRefreshWaiting = true;

        private void Refresh()
        {
            isRefreshWaiting = false;
            topBar.Refresh(Session.Current);
            activeScreen?.Refresh(Session.Current);
            Refreshed?.Invoke();
        }

        private void OnNotice(SessionNotice notice)
        {
            GameEvents.Raise(new GameEventData(GetEventKind(notice.Kind), notice.ProductId, notice.Message));
            ShowOrQueue(notice.Message, notice.Kind == SessionNoticeKind.SoldWithLoss);
        }

        private void OnSocialNotice(SocialNotice notice) => ShowOrQueue(notice.Message, false);

        private void ShowOrQueue(string message, bool isError)
        {
            if (!toast.ClassListContains(VisibleToastClass))
            {
                ShowMessage(message, isError);
            }
            else if (waitingMessages.Count < MaxWaitingMessages)
            {
                waitingMessages.Enqueue((message, isError));
            }
        }

        private void ShowNextMessage()
        {
            toast.RemoveFromClassList(VisibleToastClass);
            if (waitingMessages.Count > 0)
            {
                (string message, bool isError) = waitingMessages.Dequeue();
                ShowMessage(message, isError);
            }
        }

        private static GameEventKind GetEventKind(SessionNoticeKind kind) => kind switch
        {
            SessionNoticeKind.SoldWithProfit => GameEventKind.ItemSold,
            SessionNoticeKind.SoldWithLoss => GameEventKind.LossTaken,
            SessionNoticeKind.RoyaltyReceived => GameEventKind.RoyaltyReceived,
            SessionNoticeKind.TaxPaid => GameEventKind.TaxPaid,
            SessionNoticeKind.AidReceived => GameEventKind.AidReceived,
            SessionNoticeKind.TruckReturned => GameEventKind.RoyaltyReceived,
            SessionNoticeKind.SeasonEnded => GameEventKind.SeasonEnded,
            SessionNoticeKind.FollowerGained => GameEventKind.FollowerGained,
            _ => GameEventKind.NewsPublished,
        };

        private void AddScreen(GameScreen screen) => screens.Add(screen.ScreenId, screen);

        private void AddTab(GameScreen screen, string label, string? tutorialName = null)
        {
            AddScreen(screen);
            var tab = new Button(() => ShowScreen(screen.ScreenId));
            tab.RemoveFromClassList(Button.ussClassName);
            tab.AddToClassList("tab");
            tab.name = tutorialName;
            tab.Add(Ui.Text(label, "tab__label"));
            tabs.Add(screen.ScreenId, tab);
            tabBar.Add(tab);
        }
    }
}

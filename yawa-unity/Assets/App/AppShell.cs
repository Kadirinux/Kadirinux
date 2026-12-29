using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Features.Market;
using Yawa.Features.Season;
using Yawa.Features.Settings;
using Yawa.Features.Shop;
using Yawa.Features.Storage;
using Yawa.Features.Welcome;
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
        private const long ToastDurationMs = 2400;

        private readonly SafeAreaElement safeArea = new SafeAreaElement();
        private readonly VisualElement screenArea = new VisualElement().WithClass("screen");
        private readonly VisualElement tabBar = new VisualElement().WithClass("tab-bar");
        private readonly BottomSheet sheet = new BottomSheet();
        private readonly Label toast = Ui.Text(string.Empty, "toast", "strong");
        private readonly Dictionary<string, GameScreen> screens = new Dictionary<string, GameScreen>();
        private readonly Dictionary<string, Button> tabs = new Dictionary<string, Button>();
        private readonly IVisualElementScheduledItem toastTimer;
        private GameScreen? activeScreen;
        private bool isActionRunning;

        public AppShell(IGameSession session)
        {
            Session = session;
            AddToClassList("app");

            AddScreen(new WelcomeScreen(() => ShowScreen(ScreenIds.Shop)));
            AddTab(new ShopScreen(this, () => OpenSheet(new SettingsSheet())), "Dükkân");
            AddTab(new MarketScreen(this), "Pazar");
            AddTab(new StorageScreen(this), "Depo");
            AddTab(new SeasonScreen(this), "Sezon");

            var companionLayer = new VisualElement
            {
                name = CompanionLayerName,
                pickingMode = PickingMode.Ignore,
            };
            toast.pickingMode = PickingMode.Ignore;
            var overlay = new VisualElement { pickingMode = PickingMode.Ignore };
            overlay.WithClass("fill-layer").WithChildren(sheet, companionLayer.WithClass("fill-layer"), toast);

            var body = new VisualElement().WithClass("screen").WithChildren(screenArea, tabBar, overlay);
            safeArea.Add(body);
            Add(safeArea);

            toastTimer = toast.schedule.Execute(() => toast.RemoveFromClassList(VisibleToastClass));
            toastTimer.Pause();
            sheet.Closed += () => activeScreen?.Refresh(Session.Current);

            // Kabuk paneldeyken dinler; yeniden kurulduğunda eski kabuk oturuma bağlı kalmaz.
            RegisterCallback<AttachToPanelEvent>(_ => Session.Changed += RefreshActiveScreen);
            RegisterCallback<DetachFromPanelEvent>(_ => Session.Changed -= RefreshActiveScreen);
            ShowScreen(ScreenIds.Welcome);
        }

        public IGameSession Session { get; }

        public void ShowScreen(string screenId)
        {
            if (!screens.TryGetValue(screenId, out GameScreen? screen))
            {
                Debug.LogError($"Bilinmeyen ekran: {screenId}");
                return;
            }

            sheet.Close();
            activeScreen = screen;
            screenArea.Clear();
            screenArea.Add(screen);
            screen.Refresh(Session.Current);
            tabBar.style.display = screenId == ScreenIds.Welcome ? DisplayStyle.None : DisplayStyle.Flex;
            foreach (KeyValuePair<string, Button> tab in tabs)
            {
                tab.Value.EnableInClassList(SelectedTabClass, tab.Key == screenId);
            }

            GameEvents.Raise(new GameEventData(GameEventKind.ScreenChanged, screenId));
        }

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

        public void ShowMessage(string message, bool isError)
        {
            toast.text = message;
            toast.EnableInClassList("toast--error", isError);
            toast.AddToClassList(VisibleToastClass);
            toastTimer.ExecuteLater(ToastDurationMs);
        }

        public void RefreshClock()
        {
            safeArea.Apply();
            activeScreen?.RefreshClock(Session.Current.Season);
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

        private void RefreshActiveScreen() => activeScreen?.Refresh(Session.Current);

        private void AddScreen(GameScreen screen) => screens.Add(screen.ScreenId, screen);

        private void AddTab(GameScreen screen, string label)
        {
            AddScreen(screen);
            var tab = new Button(() => ShowScreen(screen.ScreenId));
            tab.RemoveFromClassList(Button.ussClassName);
            tab.AddToClassList("tab");
            tab.Add(Ui.Text(label, "tab__label"));
            tabs.Add(screen.ScreenId, tab);
            tabBar.Add(tab);
        }
    }
}

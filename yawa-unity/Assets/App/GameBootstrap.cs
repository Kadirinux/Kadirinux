using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Core.Settings;
using Yawa.Core.UI;
using Yawa.Feedback;
using Yawa.Session;

namespace Yawa.App
{
    /// <summary>Oyunun giriş noktası. Sahneye elle nesne eklemek gerekmez.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const string PanelSettingsResource = "YawaPanelSettings";
        private const string RootTreeResource = "YawaRoot";
        private const string SaveFileName = "yawa-kayit.json";
        private const int TargetFrameRate = 60;
        private const string DefaultPlayerName = "Tüccar";

        // Oturum arayüzden uzun yaşar: arayüz yeniden kurulsa da oyuncunun parası kaybolmaz.
        private EconomyGameSession? session;
        private GameSaveStore? saveStore;
        private AppShell? shell;
        private string startScreenId = ScreenIds.Shop;
        private int loadedVersion = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            var panelSettings = Resources.Load<PanelSettings>(PanelSettingsResource);
            var rootTree = Resources.Load<VisualTreeAsset>(RootTreeResource);
            if (panelSettings == null || rootTree == null)
            {
                Debug.LogError("Arayüz dosyaları eksik. Unity menüsünden Yawa > Projeyi Hazırla komutunu çalıştır.");
                return;
            }

            // Nesne kapalıyken kurulur ki arayüz, dinleyici kaydedilmeden yüklenmesin.
            var host = new GameObject("Yawa");
            host.SetActive(false);
            var panelRenderer = host.AddComponent<PanelRenderer>();
            panelRenderer.panelSettings = panelSettings;
            panelRenderer.visualTreeAsset = rootTree;
            host.AddComponent<GameBootstrap>();
            host.SetActive(true);
            DontDestroyOnLoad(host);
        }

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            GamePreferences.SystemPrefersReducedMotion = SystemMotion.IsReduced();
            saveStore = new GameSaveStore(Path.Combine(Application.persistentDataPath, SaveFileName));
            session = saveStore.LoadSession(out Exception? problem);
            if (problem != null)
            {
                Debug.LogException(problem);
            }

            if (session == null)
            {
                session = EconomyGameSession.CreateNew(DefaultPlayerName, (ulong)DateTime.UtcNow.Ticks);
                startScreenId = ScreenIds.Welcome;
            }

            GetComponent<PanelRenderer>().RegisterUIReloadCallback(BuildInterface);
        }

        private void Update()
        {
            if (session == null || shell == null)
            {
                return;
            }

            // Android geri tuşu Escape olarak gelir.
            if (Input.GetKeyDown(KeyCode.Escape) && !shell.HandleBack())
            {
                Application.Quit();
            }

            shell.UpdateFrame(Input.touchCount > 0 || Input.GetMouseButton(0));

            // Karşılama ekranında pazar bekler; yeni oyuncu ilk günü kaçırmaz.
            if (shell.IsPlaying)
            {
                session.Tick(TimeSpan.FromSeconds(Time.unscaledDeltaTime));
            }
        }

        // Android uygulamayı haber vermeden kapatabilir; arka plana geçiş son güvenli andır.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                Save();
            }
        }

        private void OnApplicationQuit() => Save();

        private void OnDestroy() => GetComponent<PanelRenderer>().UnregisterUIReloadCallback(BuildInterface);

        private void BuildInterface(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            // Aynı sürüm için tekrar çağrılırsa ikinci bir kabuk eklenmez.
            if (version == loadedVersion || session == null)
            {
                return;
            }

            loadedVersion = version;
            shell = new AppShell(session, startScreenId);
            root.Add(shell);
        }

        private void Save()
        {
            if (session == null || saveStore == null)
            {
                return;
            }

            try
            {
                saveStore.Write(session.CreateSave(DateTimeOffset.UtcNow));
            }
            catch (IOException exception)
            {
                // Depolama doluysa oyun çökmesin; bir sonraki geçişte yeniden denenir.
                Debug.LogException(exception);
            }
        }
    }
}

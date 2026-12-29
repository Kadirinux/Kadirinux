using System;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Sample;
using Yawa.Shared.Contracts;

namespace Yawa.App
{
    /// <summary>Oyunun giriş noktası. Sahneye elle nesne eklemek gerekmez.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const string PanelSettingsResource = "YawaPanelSettings";
        private const string RootTreeResource = "YawaRoot";
        private const int TargetFrameRate = 60;
        private const float ClockIntervalSeconds = 1f;
        private const string DefaultPlayerName = "Tüccar";

        // Oturum arayüzden uzun yaşar: arayüz yeniden kurulsa da oyuncunun parası kaybolmaz.
        private readonly IGameSession session = CreateSession();
        private AppShell? shell;
        private int loadedVersion = -1;
        private float secondsUntilClock;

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

        // Ekonomi motoru hazır olunca yalnızca burası değişir.
        private static IGameSession CreateSession() => new SampleGameSession(DefaultPlayerName, DateTimeOffset.UtcNow);

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            GetComponent<PanelRenderer>().RegisterUIReloadCallback(BuildInterface);
        }

        private void OnDestroy() => GetComponent<PanelRenderer>().UnregisterUIReloadCallback(BuildInterface);

        private void BuildInterface(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            // Aynı sürüm için tekrar çağrılırsa ikinci bir kabuk eklenmez.
            if (version == loadedVersion)
            {
                return;
            }

            loadedVersion = version;
            shell = new AppShell(session);
            root.Add(shell);
        }

        private void Update()
        {
            if (shell == null)
            {
                return;
            }

            // Android geri tuşu Escape olarak gelir.
            if (Input.GetKeyDown(KeyCode.Escape) && !shell.HandleBack())
            {
                Application.Quit();
            }

            secondsUntilClock -= Time.unscaledDeltaTime;
            if (secondsUntilClock <= 0f)
            {
                secondsUntilClock = ClockIntervalSeconds;
                session.Tick(DateTimeOffset.UtcNow);
                shell.RefreshClock();
            }
        }
    }
}

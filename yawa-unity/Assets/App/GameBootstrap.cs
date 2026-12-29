using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Bazaar;
using Yawa.Bazaar.Core;
using Yawa.Core.Settings;
using Yawa.Feedback;

namespace Yawa.App
{
    /// <summary>Oyunun giriş noktası. Sahneye elle nesne eklemek gerekmez.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const string PanelSettingsResource = "YawaPanelSettings";
        private const string RootTreeResource = "YawaRoot";
        private const string SaveFileName = "yawa-carsi.txt";
        private const int TargetFrameRate = 60;

        private static readonly DateTime FirstDay = new DateTime(1970, 1, 1);

        // Oyun arayüzden uzun yaşar: arayüz yeniden kurulsa da oyuncunun günü kaybolmaz.
        private BazaarGame? game;
        private BazaarView? view;
        private SoundPlayer? sounds;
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
            var save = new SaveFile(Path.Combine(Application.persistentDataPath, SaveFileName));
            var haptics = new HapticPlayer();
            sounds = new SoundPlayer();
            game = new BazaarGame(save.Read(), GamePreferences.IsMotionReduced, (DateTime.Now.Date - FirstDay).Days);
            game.SoundRequested += sounds.Play;
            game.HapticRequested += haptics.Play;
            game.SaveRequested += save.Write;
            GetComponent<PanelRenderer>().RegisterUIReloadCallback(BuildInterface);
        }

        private void Update()
        {
            if (game == null || view == null)
            {
                return;
            }

            // Android geri tuşu Escape olarak gelir.
            if (Input.GetKeyDown(KeyCode.Escape) && !game.Back())
            {
                Application.Quit();
            }

            sounds?.PrepareNext();
            view.UpdateFrame(Time.unscaledDeltaTime);
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                view?.Release();
            }
        }

        private void OnDestroy()
        {
            GetComponent<PanelRenderer>().UnregisterUIReloadCallback(BuildInterface);
            sounds?.Dispose();
        }

        private void BuildInterface(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            // Aynı sürüm için tekrar çağrılırsa ikinci bir sahne eklenmez.
            if (version == loadedVersion || game == null)
            {
                return;
            }

            loadedVersion = version;
            view = new BazaarView(game);
            root.Add(view);
        }
    }
}

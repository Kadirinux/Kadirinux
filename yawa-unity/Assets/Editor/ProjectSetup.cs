using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Yawa.Editor
{
    /// <summary>
    /// Proje ayarlarının tek kaynağı. Tekrar çalıştırmak güvenlidir;
    /// Android derlemesi de her seferinde önce bunu çağırır.
    /// </summary>
    public static class ProjectSetup
    {
        public const string MainScenePath = "Assets/App/Main.unity";

        // Play'e ilk yüklemeden sonra değiştirilemez; yayından önce kesinleşmeli.
        private const string ApplicationId = "com.kadirinux.yawa";
        private const string CompanyName = "Kadirinux";
        private const string ProductName = "Yawa Dünyası";
        private const string Version = "0.1.0";
        private const string ThemePath = "Assets/Core/Theme/Resources/YawaRuntimeTheme.tss";
        private const string PanelSettingsPath = "Assets/Core/Theme/Resources/YawaPanelSettings.asset";

        // 360 birim genişlik, bir USS pikselini yaklaşık bir Android dp'sine eşitler.
        private static readonly Vector2Int ReferenceResolution = new Vector2Int(360, 800);

        [MenuItem("Yawa/Projeyi Hazırla")]
        public static void Apply()
        {
            ApplyPlayerSettings();
            CreatePanelSettings();
            CreateMainScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Yawa projesi hazır.");
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // VARSAYIM: Oyun yalnızca dikey oynanır.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;

            // Geri tuşu GameBootstrap'ta Escape olarak dinleniyor; tahminli geri bu olayı göndermez.
            PlayerSettings.Android.predictiveBackSupport = false;
        }

        private static void CreatePanelSettings()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null)
            {
                throw new FileNotFoundException("Arayüz teması içe aktarılamadı.", ThemePath);
            }

            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            bool isNew = settings == null;
            if (isNew)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
            }

            settings!.themeStyleSheet = theme;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = ReferenceResolution;
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0f;

            if (isNew)
            {
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            }

            EditorUtility.SetDirty(settings);
        }

        private static void CreateMainScene()
        {
            if (!File.Exists(MainScenePath))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                // Arayüz ekranı kaplar; kamera yalnızca arka planı temizler.
                var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Yawa.Core.Theme.YawaColors.Canvas;
                camera.cullingMask = 0;
                if (!EditorSceneManager.SaveScene(scene, MainScenePath))
                {
                    throw new InvalidOperationException($"Sahne kaydedilemedi: {MainScenePath}");
                }
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
        }
    }
}

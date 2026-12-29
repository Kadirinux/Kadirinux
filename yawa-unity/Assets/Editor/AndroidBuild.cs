using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Yawa.Editor
{
    /// <summary>
    /// APK veya AAB üretir. Menüden ya da komut satırından:
    /// -executeMethod Yawa.Editor.AndroidBuild.Build
    /// </summary>
    public static class AndroidBuild
    {
        private const string DefaultOutputPath = "Builds/Android/yawa.apk";
        private const string OutputPathArgument = "-customBuildPath";
        private const string BundleExtension = ".aab";

        [MenuItem("Yawa/Android APK Derle")]
        public static void Build()
        {
            ProjectSetup.Apply();
            string outputPath = GetArgument(OutputPathArgument) ?? DefaultOutputPath;
            string? outputFolder = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputFolder))
            {
                Directory.CreateDirectory(outputFolder);
            }

            EditorUserBuildSettings.buildAppBundle = outputPath.EndsWith(BundleExtension, StringComparison.OrdinalIgnoreCase);
            ApplySigning();

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });

            // İstisna, komut satırında Unity'nin hata koduyla çıkmasını sağlar.
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"Android derlemesi başarısız: {report.summary.totalErrors} hata.");
            }

            Debug.Log($"Android paketi hazır: {outputPath}");
        }

        /// <summary>
        /// İmza bilgisi yalnızca ortam değişkenlerinden okunur. Yoksa Unity'nin hata ayıklama
        /// imzası kullanılır; o paket telefona kurulur ama Play'e yüklenemez.
        /// </summary>
        private static void ApplySigning()
        {
            string? keystorePath = Environment.GetEnvironmentVariable("YAWA_KEYSTORE_PATH");
            bool hasKeystore = !string.IsNullOrEmpty(keystorePath);
            PlayerSettings.Android.useCustomKeystore = hasKeystore;
            if (!hasKeystore)
            {
                return;
            }

            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = GetRequiredVariable("YAWA_KEYSTORE_PASSWORD");
            PlayerSettings.Android.keyaliasName = GetRequiredVariable("YAWA_KEY_ALIAS");
            PlayerSettings.Android.keyaliasPass = GetRequiredVariable("YAWA_KEY_PASSWORD");
        }

        private static string GetRequiredVariable(string name)
        {
            string? value = Environment.GetEnvironmentVariable(name);
            return !string.IsNullOrEmpty(value)
                ? value!
                : throw new BuildFailedException($"YAWA_KEYSTORE_PATH verildi ama {name} boş.");
        }

        private static string? GetArgument(string name)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, name);
            return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
        }
    }
}

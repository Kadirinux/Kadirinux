using UnityEngine;

namespace Yawa.Core.Settings
{
    /// <summary>Oyuncunun telefonda saklanan tercihleri.</summary>
    public static class GamePreferences
    {
        private const string SoundKey = "yawa.settings.sound";
        private const string VibrationKey = "yawa.settings.vibration";
        private const string MotionKey = "yawa.settings.motion";

        public static bool IsSoundOn
        {
            get => Read(SoundKey, true);
            set => Write(SoundKey, value);
        }

        public static bool IsVibrationOn
        {
            get => Read(VibrationKey, true);
            set => Write(VibrationKey, value);
        }

        /// <summary>Oyuncu seçim yapmadıysa telefonun animasyon ayarı geçerlidir.</summary>
        public static bool IsMotionOn
        {
            get => Read(MotionKey, !SystemPrefersReducedMotion);
            set => Write(MotionKey, value);
        }

        public static bool IsMotionReduced => !IsMotionOn;

        /// <summary>Açılışta bir kez okunur.</summary>
        public static bool SystemPrefersReducedMotion { get; set; }

        private static bool Read(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) == 1;

        private static void Write(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}

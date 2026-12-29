using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Core.UI;

namespace Yawa.Features.Settings
{
    /// <summary>Oyuncu tercihleri. Hesap silme, hesaplar çevrimiçi sürümle gelince buraya eklenecek.</summary>
    public sealed class SettingsSheet : VisualElement
    {
        public const string SoundKey = "yawa.settings.sound";
        public const string VibrationKey = "yawa.settings.vibration";

        public SettingsSheet()
        {
            this.WithChildren(
                Ui.Title("Ayarlar"),
                CreateSwitch("Ses", SoundKey),
                CreateSwitch("Titreşim", VibrationKey),
                Ui.Text($"Sürüm {Application.version}", "muted"));
        }

        private static VisualElement CreateSwitch(string label, string preferenceKey)
        {
            LipButton? button = null;
            button = new LipButton(GetCaption(label, preferenceKey), LipTone.Neutral, () =>
            {
                PlayerPrefs.SetInt(preferenceKey, IsEnabled(preferenceKey) ? 0 : 1);
                PlayerPrefs.Save();
                button!.Caption = GetCaption(label, preferenceKey);
            });
            return button;
        }

        private static bool IsEnabled(string preferenceKey) => PlayerPrefs.GetInt(preferenceKey, 1) == 1;

        private static string GetCaption(string label, string preferenceKey) =>
            $"{label}: {(IsEnabled(preferenceKey) ? "Açık" : "Kapalı")}";
    }
}

using System;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Core.Settings;
using Yawa.Core.UI;

namespace Yawa.Features.Settings
{
    /// <summary>Oyuncu tercihleri. Hesap silme, hesaplar çevrimiçi sürümle gelince buraya eklenecek.</summary>
    public sealed class SettingsSheet : VisualElement
    {
        public SettingsSheet()
        {
            this.WithChildren(
                Ui.Title("Ayarlar"),
                CreateSwitch("Ses", () => GamePreferences.IsSoundOn, isOn => GamePreferences.IsSoundOn = isOn),
                CreateSwitch("Titreşim", () => GamePreferences.IsVibrationOn, isOn => GamePreferences.IsVibrationOn = isOn),
                CreateSwitch("Hareketli efektler", () => GamePreferences.IsMotionOn, isOn => GamePreferences.IsMotionOn = isOn),
                Ui.Text("Efektler kapalıyken uçan ürünler ve sallanmalar yerine kısa yazılar görünür.", "muted"),
                Ui.Text($"Sürüm {Application.version}", "muted"));
        }

        private static VisualElement CreateSwitch(string label, Func<bool> read, Action<bool> write)
        {
            LipButton? button = null;
            button = new LipButton(GetCaption(label, read()), LipTone.Neutral, () =>
            {
                write(!read());
                button!.Caption = GetCaption(label, read());
            });
            return button;
        }

        private static string GetCaption(string label, bool isOn) => $"{label}: {(isOn ? "Açık" : "Kapalı")}";
    }
}

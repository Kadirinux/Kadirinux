using System;
using UnityEngine.UIElements;

namespace Yawa.Core.UI
{
    public enum LipTone
    {
        Green,
        Gold,
        Red,
        Purple,
        Neutral,
    }

    /// <summary>
    /// Koyu bir tabanın üstünde duran düğme. Basılınca yüzü tabanın içine çöker;
    /// hareket YawaTheme.uss içindeki :active kuralındadır.
    /// </summary>
    public sealed class LipButton : Button
    {
        private readonly Label faceLabel;

        public LipButton(string label, LipTone tone, Action onClick)
            : base(onClick)
        {
            // Temanın hazır düğme görünümü bizimkiyle karışmasın.
            RemoveFromClassList(ussClassName);
            AddToClassList("lip-button");
            AddToClassList($"lip-button--{tone.ToString().ToLowerInvariant()}");

            var lip = new VisualElement { pickingMode = PickingMode.Ignore };
            lip.AddToClassList("lip-button__lip");
            hierarchy.Add(lip);

            faceLabel = new Label(label) { pickingMode = PickingMode.Ignore };
            faceLabel.AddToClassList("lip-button__face");
            hierarchy.Add(faceLabel);
        }

        public string Caption
        {
            get => faceLabel.text;
            set => faceLabel.text = value;
        }
    }
}
